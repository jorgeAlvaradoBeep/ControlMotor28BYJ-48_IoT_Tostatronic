using Plugin.BLE.Abstractions;
using Plugin.BLE.Abstractions.Contracts;

namespace MotorControlApp.Services;

public interface IBluetoothService
{
    bool IsBluetoothEnabled { get; }
    bool IsConnected { get; }
    string? ConnectedDeviceName { get; }
    BluetoothState State { get; }

    event EventHandler<string>? DataReceived;
    event EventHandler<bool>? ConnectionStateChanged;

    Task<bool> CheckAndRequestPermissionsAsync();
    Task<IEnumerable<IDevice>> ScanForDevicesAsync(CancellationToken cancellationToken = default);
    Task<bool> ConnectToDeviceAsync(IDevice device);
    Task DisconnectAsync();
    Task<bool> SendDataAsync(string data);
}
