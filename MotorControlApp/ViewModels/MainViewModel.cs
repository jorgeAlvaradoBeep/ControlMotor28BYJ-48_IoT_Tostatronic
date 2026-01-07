using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MotorControlApp.Services;
using Plugin.BLE.Abstractions.Contracts;
using System.Collections.ObjectModel;

namespace MotorControlApp.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly IBluetoothService _bluetoothService;

    [ObservableProperty]
    private bool _isScanning;

    [ObservableProperty]
    private bool _isConnecting;

    [ObservableProperty]
    private bool _isConnected;

    [ObservableProperty]
    private string _connectionStatus = "Desconectado";

    [ObservableProperty]
    private string _connectedDeviceName = string.Empty;

    [ObservableProperty]
    private IDevice? _selectedDevice;

    [ObservableProperty]
    private string _targetDegrees = "0";

    [ObservableProperty]
    private string _currentPosition = "0";

    [ObservableProperty]
    private bool _isMotorMoving;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _canSendCommand;

    [ObservableProperty]
    private bool _canConnect;

    [ObservableProperty]
    private bool _canScan = true;

    public ObservableCollection<IDevice> DiscoveredDevices { get; } = new();

    public MainViewModel(IBluetoothService bluetoothService)
    {
        _bluetoothService = bluetoothService;
        _bluetoothService.DataReceived += OnDataReceived;
        _bluetoothService.ConnectionStateChanged += OnConnectionStateChanged;

        UpdateCommandStates();
    }

    private void OnConnectionStateChanged(object? sender, bool isConnected)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            IsConnected = isConnected;
            if (isConnected)
            {
                ConnectionStatus = "Conectado";
                ConnectedDeviceName = _bluetoothService.ConnectedDeviceName ?? "Dispositivo";
                StatusMessage = "Conexion exitosa";
            }
            else
            {
                ConnectionStatus = "Desconectado";
                ConnectedDeviceName = string.Empty;
                StatusMessage = "Conexion perdida";
            }
            UpdateCommandStates();
        });
    }

    private void OnDataReceived(object? sender, string data)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            ProcessReceivedData(data);
        });
    }

    private void ProcessReceivedData(string data)
    {
        // Parse data from ESP32
        // Expected formats:
        // POS:XXX - Current position in degrees
        // MOVING:1 or MOVING:0 - Motor is moving or stopped
        // ACK - Command acknowledged

        var trimmedData = data.Trim();

        if (trimmedData.StartsWith("POS:"))
        {
            var posStr = trimmedData.Substring(4);
            CurrentPosition = posStr;
            IsMotorMoving = false;
            StatusMessage = $"Posicion actual: {posStr} grados";
        }
        else if (trimmedData.StartsWith("MOVING:"))
        {
            var movingStr = trimmedData.Substring(7);
            IsMotorMoving = movingStr == "1";
            StatusMessage = IsMotorMoving ? "Motor en movimiento..." : "Motor detenido";
        }
        else if (trimmedData == "ACK")
        {
            StatusMessage = "Comando recibido";
        }
        else if (trimmedData.StartsWith("ERROR:"))
        {
            StatusMessage = $"Error: {trimmedData.Substring(6)}";
        }
    }

    [RelayCommand]
    private async Task ScanForDevicesAsync()
    {
        if (IsScanning) return;

        try
        {
            IsScanning = true;
            StatusMessage = "Verificando permisos...";

            // Verificar y solicitar permisos
            var hasPermissions = await _bluetoothService.CheckAndRequestPermissionsAsync();
            if (!hasPermissions)
            {
                StatusMessage = "Se requieren permisos de Bluetooth y Ubicacion";
                return;
            }

            // Verificar si Bluetooth esta activado
            if (!_bluetoothService.IsBluetoothEnabled)
            {
                StatusMessage = "Activa el Bluetooth en tu dispositivo";
                return;
            }

            StatusMessage = "Buscando dispositivos...";
            DiscoveredDevices.Clear();

            var devices = await _bluetoothService.ScanForDevicesAsync();

            foreach (var device in devices)
            {
                DiscoveredDevices.Add(device);
            }

            if (DiscoveredDevices.Count == 0)
            {
                StatusMessage = "No se encontraron dispositivos. Verifica que el ESP32 este encendido.";
            }
            else
            {
                StatusMessage = $"Se encontraron {DiscoveredDevices.Count} dispositivos";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error al escanear: {ex.Message}";
        }
        finally
        {
            IsScanning = false;
        }
    }

    [RelayCommand]
    private async Task ConnectToDeviceAsync()
    {
        if (SelectedDevice == null || IsConnecting) return;

        try
        {
            IsConnecting = true;
            StatusMessage = $"Conectando a {SelectedDevice.Name}...";

            var success = await _bluetoothService.ConnectToDeviceAsync(SelectedDevice);

            if (!success)
            {
                StatusMessage = "Error al conectar. Verifica que el dispositivo este encendido.";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error de conexion: {ex.Message}";
        }
        finally
        {
            IsConnecting = false;
        }
    }

    [RelayCommand]
    private async Task DisconnectAsync()
    {
        await _bluetoothService.DisconnectAsync();
        StatusMessage = "Desconectado";
    }

    [RelayCommand]
    private async Task SendMoveCommandAsync()
    {
        if (!IsConnected || string.IsNullOrEmpty(TargetDegrees)) return;

        if (!double.TryParse(TargetDegrees, out var degrees))
        {
            StatusMessage = "Ingresa un valor numerico valido";
            return;
        }

        // Send command to ESP32: MOVE:XXX
        var command = $"MOVE:{degrees:F1}\n";
        var success = await _bluetoothService.SendDataAsync(command);

        if (success)
        {
            IsMotorMoving = true;
            StatusMessage = $"Enviando comando: girar {degrees} grados";
        }
        else
        {
            StatusMessage = "Error al enviar comando";
        }
    }

    [RelayCommand]
    private async Task StopMotorAsync()
    {
        if (!IsConnected) return;

        var success = await _bluetoothService.SendDataAsync("STOP\n");

        if (success)
        {
            StatusMessage = "Comando de parada enviado";
        }
        else
        {
            StatusMessage = "Error al enviar comando de parada";
        }
    }

    [RelayCommand]
    private async Task SetHomePositionAsync()
    {
        if (!IsConnected) return;

        var success = await _bluetoothService.SendDataAsync("HOME\n");

        if (success)
        {
            CurrentPosition = "0";
            StatusMessage = "Posicion home establecida";
        }
        else
        {
            StatusMessage = "Error al establecer home";
        }
    }

    [RelayCommand]
    private async Task RequestPositionAsync()
    {
        if (!IsConnected) return;

        var success = await _bluetoothService.SendDataAsync("GETPOS\n");

        if (!success)
        {
            StatusMessage = "Error al solicitar posicion";
        }
    }

    partial void OnIsConnectedChanged(bool value)
    {
        UpdateCommandStates();
    }

    partial void OnIsMotorMovingChanged(bool value)
    {
        UpdateCommandStates();
    }

    partial void OnSelectedDeviceChanged(IDevice? value)
    {
        UpdateCommandStates();
    }

    partial void OnIsScanningChanged(bool value)
    {
        UpdateCommandStates();
    }

    partial void OnIsConnectingChanged(bool value)
    {
        UpdateCommandStates();
    }

    private void UpdateCommandStates()
    {
        CanSendCommand = IsConnected && !IsMotorMoving;
        CanConnect = SelectedDevice != null && !IsConnected && !IsConnecting;
        CanScan = !IsScanning && !IsConnected && !IsConnecting;
    }
}
