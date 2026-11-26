namespace IotDashboard.Api.Hardware;

public interface IHardware : IDisposable
{
    SensorReading Read();
    DeviceState GetDeviceState();
    DeviceState SetDevice(DeviceKind kind, bool on);
}
