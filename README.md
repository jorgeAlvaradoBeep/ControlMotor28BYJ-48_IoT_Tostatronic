# Control Motor 28BYJ-48 IoT

Aplicacion movil multiplataforma (iOS/Android) para controlar un motor paso a paso 28BYJ-48 mediante Bluetooth BLE usando un ESP32 DevKit V1.

## Caracteristicas

- **Aplicacion .NET MAUI** compatible con Android e iOS
- **Conexion Bluetooth BLE** con ESP32
- **Control de posicion** en grados (positivos y negativos)
- **Visualizacion en tiempo real** de la posicion actual del motor
- **Interfaz intuitiva** con indicadores de estado de conexion

## Estructura del Proyecto

```
ControlMotor28BYJ-48_IoT_Tostatronic/
├── MotorControlApp/              # Aplicacion .NET MAUI
│   ├── Services/                 # Servicios de Bluetooth
│   ├── ViewModels/               # Logica de la aplicacion
│   ├── Platforms/
│   │   ├── Android/              # Configuracion Android
│   │   └── iOS/                  # Configuracion iOS
│   └── Resources/                # Recursos graficos
│
└── ESP32_MotorControl/           # Codigo Arduino para ESP32
    └── ESP32_MotorControl.ino
```

## Hardware Requerido

- ESP32 DevKit V1
- Motor paso a paso 28BYJ-48
- Driver ULN2003
- Fuente de alimentacion 5V (para el motor)

## Diagrama de Conexiones

### ESP32 -> Driver ULN2003

| ESP32 Pin | ULN2003 Pin |
|-----------|-------------|
| GPIO 14   | IN1         |
| GPIO 27   | IN2         |
| GPIO 26   | IN3         |
| GPIO 25   | IN4         |
| GND       | GND         |

### Alimentacion

| Fuente 5V | ULN2003 |
|-----------|---------|
| +5V       | +5V     |
| GND       | GND     |

> **Nota:** El motor 28BYJ-48 requiere alimentacion externa de 5V. No alimentes el motor directamente desde el ESP32.

## Configuracion del ESP32

### Requisitos

- Arduino IDE 1.8+ o Arduino IDE 2.0+
- Soporte para ESP32 instalado

### Instalacion del soporte ESP32 en Arduino IDE

1. Abre Arduino IDE
2. Ve a **Archivo > Preferencias**
3. En "Gestor de URLs Adicionales de Tarjetas" agrega:
   ```
   https://raw.githubusercontent.com/espressif/arduino-esp32/gh-pages/package_esp32_index.json
   ```
4. Ve a **Herramientas > Placa > Gestor de tarjetas**
5. Busca "esp32" e instala **ESP32 by Espressif Systems**

### Cargar el codigo

1. Abre `ESP32_MotorControl/ESP32_MotorControl.ino`
2. Selecciona la placa: **Herramientas > Placa > ESP32 Dev Module**
3. Selecciona el puerto COM correcto
4. Haz clic en **Subir**

## Configuracion de la Aplicacion MAUI

### Requisitos

- Visual Studio 2022 (17.12+)
- Workload de .NET MAUI instalado
- .NET 9.0 SDK

### Compilar la aplicacion

1. Abre `MotorControlApp/MotorControlApp.csproj` en Visual Studio 2022
2. Restaura los paquetes NuGet
3. Selecciona el destino (Android o iOS)
4. Compila y ejecuta

### Permisos requeridos

La aplicacion solicita automaticamente los permisos necesarios:

**Android:**
- Bluetooth
- Bluetooth Admin
- Bluetooth Scan
- Bluetooth Connect
- Ubicacion (requerido para escaneo BLE en Android < 12)

**iOS:**
- Bluetooth Always Usage
- Bluetooth Peripheral Usage

## Uso de la Aplicacion

### 1. Conectar al ESP32

1. Enciende el ESP32 (aparecera como "ESP32_Motor_Control")
2. Abre la aplicacion
3. Presiona **"Buscar Dispositivos"**
4. Selecciona el ESP32 de la lista
5. Presiona **"Conectar"**
6. El indicador cambiara a verde cuando este conectado

### 2. Controlar el Motor

- **Grados a girar:** Ingresa el numero de grados
  - Valores positivos: giro en sentido horario
  - Valores negativos: giro en sentido antihorario
- **Girar Motor:** Ejecuta el movimiento
- **Detener:** Para el motor inmediatamente
- **Establecer Home:** Define la posicion actual como 0 grados

## Comandos BLE

La comunicacion entre la app y el ESP32 usa los siguientes comandos:

| Comando | Descripcion | Ejemplo |
|---------|-------------|---------|
| `MOVE:X` | Mover X grados | `MOVE:90.0` |
| `STOP` | Detener el motor | `STOP` |
| `HOME` | Establecer posicion como 0 | `HOME` |
| `GETPOS` | Solicitar posicion actual | `GETPOS` |
| `STATUS` | Obtener estado completo | `STATUS` |

### Respuestas del ESP32

| Respuesta | Descripcion |
|-----------|-------------|
| `POS:X` | Posicion actual en grados |
| `MOVING:1` | Motor en movimiento |
| `MOVING:0` | Motor detenido |
| `ACK` | Comando recibido |
| `ERROR:X` | Mensaje de error |

## Especificaciones Tecnicas

### Motor 28BYJ-48

- Voltaje: 5V DC
- Pasos por revolucion: 2048 (modo full-step con reduccion)
- Angulo de paso: 0.176 grados
- Relacion de reduccion: 1:64

### Bluetooth BLE

- Servicio UUID: `6E400001-B5A3-F393-E0A9-E50E24DCCA9E`
- TX Characteristic: `6E400002-B5A3-F393-E0A9-E50E24DCCA9E`
- RX Characteristic: `6E400003-B5A3-F393-E0A9-E50E24DCCA9E`

## Solucion de Problemas

### El ESP32 no aparece en la lista

- Verifica que el ESP32 este encendido
- Asegurate de que el codigo este cargado correctamente
- Revisa el Monitor Serie de Arduino IDE para ver mensajes de depuracion
- En Android, activa la ubicacion (requerida para escaneo BLE)

### No se puede conectar

- Desconecta cualquier otra aplicacion que use Bluetooth
- Reinicia el ESP32
- Cierra y abre la aplicacion
- Verifica que los permisos esten concedidos

### El motor no se mueve

- Verifica las conexiones del cableado
- Asegurate de que el motor tenga alimentacion de 5V
- Revisa el Monitor Serie para ver los comandos recibidos

## Licencia

Este proyecto es de codigo abierto. Puedes usarlo, modificarlo y distribuirlo libremente.

## Autor

**Tostatronic**

---

Si tienes preguntas o sugerencias, abre un issue en el repositorio.
