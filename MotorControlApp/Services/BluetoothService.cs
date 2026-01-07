using Plugin.BLE;
using Plugin.BLE.Abstractions;
using Plugin.BLE.Abstractions.Contracts;
using Plugin.BLE.Abstractions.EventArgs;
using System.Text;

namespace MotorControlApp.Services;

public class BluetoothService : IBluetoothService
{
    private readonly IBluetoothLE _bluetoothLE;
    private readonly IAdapter _adapter;
    private IDevice? _connectedDevice;
    private ICharacteristic? _writeCharacteristic;
    private ICharacteristic? _notifyCharacteristic;
    private readonly List<IDevice> _discoveredDevices = new();

    // UUIDs for ESP32 BLE UART Service (standard Nordic UART Service)
    private static readonly Guid ServiceUuid = Guid.Parse("6E400001-B5A3-F393-E0A9-E50E24DCCA9E");
    private static readonly Guid TxCharacteristicUuid = Guid.Parse("6E400002-B5A3-F393-E0A9-E50E24DCCA9E"); // Write
    private static readonly Guid RxCharacteristicUuid = Guid.Parse("6E400003-B5A3-F393-E0A9-E50E24DCCA9E"); // Notify

    public event EventHandler<string>? DataReceived;
    public event EventHandler<bool>? ConnectionStateChanged;

    public bool IsBluetoothEnabled => _bluetoothLE.IsOn;
    public bool IsConnected => _connectedDevice != null && _connectedDevice.State == DeviceState.Connected;
    public string? ConnectedDeviceName => _connectedDevice?.Name;
    public BluetoothState State => _bluetoothLE.State;

    public BluetoothService()
    {
        _bluetoothLE = CrossBluetoothLE.Current;
        _adapter = CrossBluetoothLE.Current.Adapter;

        _adapter.DeviceDisconnected += OnDeviceDisconnected;
        _adapter.DeviceConnectionLost += OnDeviceConnectionLost;
    }

    public async Task<bool> CheckAndRequestPermissionsAsync()
    {
        var status = await Permissions.CheckStatusAsync<Permissions.Bluetooth>();
        if (status != PermissionStatus.Granted)
        {
            status = await Permissions.RequestAsync<Permissions.Bluetooth>();
        }

        if (status != PermissionStatus.Granted)
            return false;

        // En Android tambien necesitamos permisos de ubicacion para BLE
        var locationStatus = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
        if (locationStatus != PermissionStatus.Granted)
        {
            locationStatus = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
        }

        return status == PermissionStatus.Granted;
    }

    private void OnDeviceDisconnected(object? sender, DeviceEventArgs e)
    {
        if (_connectedDevice?.Id == e.Device.Id)
        {
            CleanupConnection();
            ConnectionStateChanged?.Invoke(this, false);
        }
    }

    private void OnDeviceConnectionLost(object? sender, DeviceErrorEventArgs e)
    {
        if (_connectedDevice?.Id == e.Device.Id)
        {
            CleanupConnection();
            ConnectionStateChanged?.Invoke(this, false);
        }
    }

    public async Task<IEnumerable<IDevice>> ScanForDevicesAsync(CancellationToken cancellationToken = default)
    {
        _discoveredDevices.Clear();

        _adapter.DeviceDiscovered += OnDeviceDiscovered;

        try
        {
            _adapter.ScanTimeout = 10000; // 10 seconds
            await _adapter.StartScanningForDevicesAsync(cancellationToken: cancellationToken);
        }
        finally
        {
            _adapter.DeviceDiscovered -= OnDeviceDiscovered;
        }

        // Filter devices that have a name (ESP32 devices should have names)
        return _discoveredDevices.Where(d => !string.IsNullOrEmpty(d.Name)).ToList();
    }

    private void OnDeviceDiscovered(object? sender, DeviceEventArgs e)
    {
        if (!_discoveredDevices.Any(d => d.Id == e.Device.Id))
        {
            _discoveredDevices.Add(e.Device);
        }
    }

    public async Task<bool> ConnectToDeviceAsync(IDevice device)
    {
        try
        {
            // Disconnect from current device if connected
            if (IsConnected)
            {
                await DisconnectAsync();
            }

            // Connect to the device
            await _adapter.ConnectToDeviceAsync(device);
            _connectedDevice = device;

            // Get the UART service
            var service = await device.GetServiceAsync(ServiceUuid);
            if (service == null)
            {
                await DisconnectAsync();
                return false;
            }

            // Get characteristics
            _writeCharacteristic = await service.GetCharacteristicAsync(TxCharacteristicUuid);
            _notifyCharacteristic = await service.GetCharacteristicAsync(RxCharacteristicUuid);

            if (_writeCharacteristic == null || _notifyCharacteristic == null)
            {
                await DisconnectAsync();
                return false;
            }

            // Subscribe to notifications
            _notifyCharacteristic.ValueUpdated += OnCharacteristicValueUpdated;
            await _notifyCharacteristic.StartUpdatesAsync();

            ConnectionStateChanged?.Invoke(this, true);
            return true;
        }
        catch (Exception)
        {
            CleanupConnection();
            return false;
        }
    }

    private void OnCharacteristicValueUpdated(object? sender, CharacteristicUpdatedEventArgs e)
    {
        var data = Encoding.UTF8.GetString(e.Characteristic.Value);
        DataReceived?.Invoke(this, data);
    }

    public async Task DisconnectAsync()
    {
        try
        {
            if (_notifyCharacteristic != null)
            {
                _notifyCharacteristic.ValueUpdated -= OnCharacteristicValueUpdated;
                await _notifyCharacteristic.StopUpdatesAsync();
            }

            if (_connectedDevice != null)
            {
                await _adapter.DisconnectDeviceAsync(_connectedDevice);
            }
        }
        catch
        {
            // Ignore errors during disconnection
        }
        finally
        {
            CleanupConnection();
            ConnectionStateChanged?.Invoke(this, false);
        }
    }

    private void CleanupConnection()
    {
        _writeCharacteristic = null;
        _notifyCharacteristic = null;
        _connectedDevice = null;
    }

    public async Task<bool> SendDataAsync(string data)
    {
        if (_writeCharacteristic == null || !IsConnected)
        {
            return false;
        }

        try
        {
            var bytes = Encoding.UTF8.GetBytes(data);
            await _writeCharacteristic.WriteAsync(bytes);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
