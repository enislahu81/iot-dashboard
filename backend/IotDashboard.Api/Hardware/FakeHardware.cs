namespace IotDashboard.Api.Hardware;

/// <summary>Simulated sensors so you can develop the API + Angular app on your laptop.</summary>
public sealed class FakeHardware : IHardware
{
    private readonly object _lock = new();
    private bool _led, _relay;

    public SensorReading Read()
    {
        double t = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 60.0;
        int light = (int)Math.Clamp(128 + 100 * Math.Sin(t / 3) + Random.Shared.Next(-8, 8), 0, 255);

        return new SensorReading(
            DateTimeOffset.UtcNow,
            Math.Round(21 + 2 * Math.Sin(t / 5) + Random.Shared.NextDouble() * 0.3, 1),
            Math.Round(45 + 5 * Math.Cos(t / 7) + Random.Shared.NextDouble(), 1),
            light,
            Math.Round(light / 255.0 * 100, 1),
            Random.Shared.NextDouble() < 0.1);
    }

    public DeviceState GetDeviceState()
    {
        lock (_lock) return new DeviceState(_led, _relay);
    }

    public DeviceState SetDevice(DeviceKind kind, bool on)
    {
        lock (_lock)
        {
            if (kind == DeviceKind.Led) _led = on; else _relay = on;
            return new DeviceState(_led, _relay);
        }
    }

    public void Dispose() { }
}
