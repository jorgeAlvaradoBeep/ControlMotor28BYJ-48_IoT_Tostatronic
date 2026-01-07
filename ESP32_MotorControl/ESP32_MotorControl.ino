/*
 * ESP32 Motor Control - 28BYJ-48 Stepper Motor
 *
 * Control de motor paso a paso 28BYJ-48 via Bluetooth BLE
 * Compatible con la aplicacion .NET MAUI MotorControlApp
 *
 * Hardware:
 * - ESP32 DevKit V1
 * - Motor 28BYJ-48 con driver ULN2003
 *
 * Conexiones:
 * - IN1 -> GPIO 14
 * - IN2 -> GPIO 27
 * - IN3 -> GPIO 26
 * - IN4 -> GPIO 25
 *
 * Autor: Tostatronic
 */

#include <BLEDevice.h>
#include <BLEServer.h>
#include <BLEUtils.h>
#include <BLE2902.h>

// ============ CONFIGURACION DEL MOTOR ============

// Pines del motor (ULN2003)
#define IN1 14
#define IN2 27
#define IN3 26
#define IN4 25

// Configuracion del motor 28BYJ-48
// El motor tiene 2048 pasos por revolucion (con reduccion de engranajes)
// En modo half-step son 4096 pasos por revolucion
#define STEPS_PER_REVOLUTION 2048  // Modo full-step
#define STEP_DELAY_US 2000         // Microsegundos entre pasos (ajusta para velocidad)

// ============ CONFIGURACION BLE ============

// UUIDs del servicio UART (Nordic UART Service)
#define SERVICE_UUID           "6E400001-B5A3-F393-E0A9-E50E24DCCA9E"
#define CHARACTERISTIC_UUID_RX "6E400002-B5A3-F393-E0A9-E50E24DCCA9E"  // Recibir datos
#define CHARACTERISTIC_UUID_TX "6E400003-B5A3-F393-E0A9-E50E24DCCA9E"  // Enviar datos

// Nombre del dispositivo BLE
#define DEVICE_NAME "ESP32_Motor_Control"

// ============ VARIABLES GLOBALES ============

BLEServer* pServer = NULL;
BLECharacteristic* pTxCharacteristic = NULL;
bool deviceConnected = false;
bool oldDeviceConnected = false;

// Estado del motor
float currentPositionDegrees = 0.0;
float targetPositionDegrees = 0.0;
bool isMoving = false;
bool stopRequested = false;

// Buffer para comandos
String commandBuffer = "";

// Secuencia de pasos (full-step mode para mayor torque)
// Secuencia: IN1, IN2, IN3, IN4
const int stepSequence[4][4] = {
  {1, 0, 0, 1},
  {1, 1, 0, 0},
  {0, 1, 1, 0},
  {0, 0, 1, 1}
};

int currentStep = 0;

// ============ DECLARACIONES ADELANTADAS ============

void processCommand(String cmd);
void sendData(String data);
void sendPosition();

// ============ CALLBACKS BLE ============

class ServerCallbacks: public BLEServerCallbacks {
    void onConnect(BLEServer* pServer) {
      deviceConnected = true;
      Serial.println("Cliente conectado");
    };

    void onDisconnect(BLEServer* pServer) {
      deviceConnected = false;
      Serial.println("Cliente desconectado");
    }
};

class RxCallbacks: public BLECharacteristicCallbacks {
    void onWrite(BLECharacteristic *pCharacteristic) {
      String rxValue = pCharacteristic->getValue();

      if (rxValue.length() > 0) {
        for (unsigned int i = 0; i < rxValue.length(); i++) {
          char c = rxValue[i];

          if (c == '\n' || c == '\r') {
            if (commandBuffer.length() > 0) {
              processCommand(commandBuffer);
              commandBuffer = "";
            }
          } else {
            commandBuffer += c;
          }
        }
      }
    }
};

// ============ FUNCIONES DEL MOTOR ============

void setupMotorPins() {
  pinMode(IN1, OUTPUT);
  pinMode(IN2, OUTPUT);
  pinMode(IN3, OUTPUT);
  pinMode(IN4, OUTPUT);

  // Apagar todas las bobinas inicialmente
  disableMotor();
}

void disableMotor() {
  digitalWrite(IN1, LOW);
  digitalWrite(IN2, LOW);
  digitalWrite(IN3, LOW);
  digitalWrite(IN4, LOW);
}

void setStep(int step) {
  digitalWrite(IN1, stepSequence[step][0]);
  digitalWrite(IN2, stepSequence[step][1]);
  digitalWrite(IN3, stepSequence[step][2]);
  digitalWrite(IN4, stepSequence[step][3]);
}

void stepMotor(int direction) {
  // direction: 1 = horario, -1 = antihorario
  currentStep += direction;

  if (currentStep > 3) currentStep = 0;
  if (currentStep < 0) currentStep = 3;

  setStep(currentStep);
  delayMicroseconds(STEP_DELAY_US);
}

float degreesToSteps(float degrees) {
  return (degrees / 360.0) * STEPS_PER_REVOLUTION;
}

void moveMotorDegrees(float degrees) {
  if (isMoving) {
    sendData("ERROR:Motor ya en movimiento");
    return;
  }

  isMoving = true;
  stopRequested = false;

  // Guardar posicion inicial y calcular posicion objetivo
  float startPosition = currentPositionDegrees;
  float targetPosition = startPosition + degrees;

  // Calcular pasos necesarios
  long steps = abs((long)round(degreesToSteps(degrees)));
  int direction = (degrees >= 0) ? 1 : -1;
  long stepsCompleted = 0;

  sendData("MOVING:1");
  Serial.print("Moviendo ");
  Serial.print(degrees);
  Serial.print(" grados (");
  Serial.print(steps);
  Serial.println(" pasos)");

  // Ejecutar movimiento
  for (long i = 0; i < steps && !stopRequested; i++) {
    stepMotor(direction);
    stepsCompleted++;

    // Permitir que BLE procese eventos cada 500 pasos
    if (i % 500 == 0) {
      delay(1);
    }
  }

  // Calcular posicion final basada en pasos completados
  float degreesCompleted = (stepsCompleted * 360.0) / STEPS_PER_REVOLUTION;
  currentPositionDegrees = startPosition + (direction * degreesCompleted);

  // Normalizar posicion entre 0 y 360
  while (currentPositionDegrees >= 360.0) currentPositionDegrees -= 360.0;
  while (currentPositionDegrees < 0.0) currentPositionDegrees += 360.0;

  // Redondear a 1 decimal para evitar errores de precision
  currentPositionDegrees = round(currentPositionDegrees * 10.0) / 10.0;

  // Apagar motor para evitar calentamiento
  disableMotor();

  isMoving = false;
  stopRequested = false;

  // Enviar posicion final
  sendPosition();
  sendData("MOVING:0");

  Serial.print("Posicion final: ");
  Serial.println(currentPositionDegrees);
}

void stopMotor() {
  if (isMoving) {
    stopRequested = true;
    Serial.println("Parada solicitada");
  }
  disableMotor();
}

void setHome() {
  currentPositionDegrees = 0.0;
  sendPosition();
  sendData("ACK");
  Serial.println("Home establecido");
}

// ============ FUNCIONES DE COMUNICACION ============

void sendData(String data) {
  if (deviceConnected && pTxCharacteristic != NULL) {
    pTxCharacteristic->setValue(data.c_str());
    pTxCharacteristic->notify();
    delay(10);  // Dar tiempo para que se envie
  }
  Serial.print("TX: ");
  Serial.println(data);
}

void sendPosition() {
  String posStr = "POS:" + String(currentPositionDegrees, 1);
  sendData(posStr);
}

void processCommand(String cmd) {
  cmd.trim();
  cmd.toUpperCase();

  Serial.print("Comando recibido: ");
  Serial.println(cmd);

  if (cmd.startsWith("MOVE:")) {
    // Comando de movimiento: MOVE:XXX.X
    String valueStr = cmd.substring(5);
    float degrees = valueStr.toFloat();

    sendData("ACK");
    moveMotorDegrees(degrees);
  }
  else if (cmd == "STOP") {
    stopMotor();
    sendData("ACK");
    sendPosition();
  }
  else if (cmd == "HOME") {
    setHome();
  }
  else if (cmd == "GETPOS") {
    sendPosition();
  }
  else if (cmd == "STATUS") {
    // Enviar estado completo
    sendPosition();
    sendData(isMoving ? "MOVING:1" : "MOVING:0");
  }
  else {
    sendData("ERROR:Comando no reconocido");
  }
}

// ============ CONFIGURACION BLE ============

void setupBLE() {
  Serial.println("Iniciando BLE...");

  // Inicializar BLE
  BLEDevice::init(DEVICE_NAME);

  // Crear servidor
  pServer = BLEDevice::createServer();
  pServer->setCallbacks(new ServerCallbacks());

  // Crear servicio
  BLEService *pService = pServer->createService(SERVICE_UUID);

  // Crear caracteristica TX (notificaciones hacia la app)
  pTxCharacteristic = pService->createCharacteristic(
    CHARACTERISTIC_UUID_TX,
    BLECharacteristic::PROPERTY_NOTIFY
  );
  pTxCharacteristic->addDescriptor(new BLE2902());

  // Crear caracteristica RX (recibir comandos de la app)
  BLECharacteristic *pRxCharacteristic = pService->createCharacteristic(
    CHARACTERISTIC_UUID_RX,
    BLECharacteristic::PROPERTY_WRITE | BLECharacteristic::PROPERTY_WRITE_NR
  );
  pRxCharacteristic->setCallbacks(new RxCallbacks());

  // Iniciar servicio
  pService->start();

  // Iniciar advertising
  BLEAdvertising *pAdvertising = BLEDevice::getAdvertising();
  pAdvertising->addServiceUUID(SERVICE_UUID);
  pAdvertising->setScanResponse(true);
  pAdvertising->setMinPreferred(0x06);
  pAdvertising->setMinPreferred(0x12);
  BLEDevice::startAdvertising();

  Serial.println("BLE listo - Esperando conexion...");
  Serial.print("Nombre del dispositivo: ");
  Serial.println(DEVICE_NAME);
}

// ============ SETUP Y LOOP ============

void setup() {
  Serial.begin(115200);
  Serial.println("\n=== ESP32 Motor Control ===");
  Serial.println("Motor: 28BYJ-48");
  Serial.println("Driver: ULN2003");

  // Configurar pines del motor
  setupMotorPins();

  // Configurar BLE
  setupBLE();

  Serial.println("\nSistema listo!");
  Serial.println("Comandos disponibles:");
  Serial.println("  MOVE:XXX.X - Mover XXX.X grados");
  Serial.println("  STOP       - Detener motor");
  Serial.println("  HOME       - Establecer posicion actual como 0");
  Serial.println("  GETPOS     - Obtener posicion actual");
  Serial.println("  STATUS     - Obtener estado completo");
}

void loop() {
  // Manejar reconexion BLE
  if (!deviceConnected && oldDeviceConnected) {
    delay(500);  // Dar tiempo al stack BLE
    pServer->startAdvertising();
    Serial.println("Reiniciando advertising...");
    oldDeviceConnected = deviceConnected;
  }

  if (deviceConnected && !oldDeviceConnected) {
    oldDeviceConnected = deviceConnected;
    // Enviar estado inicial
    delay(100);
    sendPosition();
  }

  // Leer comandos desde Serial (para debug)
  if (Serial.available()) {
    String serialCmd = Serial.readStringUntil('\n');
    serialCmd.trim();
    if (serialCmd.length() > 0) {
      processCommand(serialCmd);
    }
  }

  delay(10);  // Pequeña pausa para estabilidad
}
