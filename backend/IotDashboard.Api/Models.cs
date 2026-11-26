namespace IotDashboard.Api;

public record SensorReading(
    DateTimeOffset Timestamp,
    double? TemperatureC,
    double? HumidityPercent,
    int? LightRaw,
    double? LightPercent,
    bool Motion);

public record DeviceState(bool Led, bool Relay);

public enum DeviceKind { Led, Relay }

public record SetDeviceRequest(bool On);

public sealed class HardwareOptions
{
    /// <summary>Force fake hardware (always used automatically when not running on Linux).</summary>
    public bool UseFake { get; set; }

    // BCM pin numbers
    public int DhtPin { get; set; } = 22;
    public int PirPin { get; set; } = 23;
    public int LedPin { get; set; } = 24;
    public int RelayPin { get; set; } = 25;
    public bool RelayActiveLow { get; set; } = false;

    // ADC0834 (same pins as the SunFounder lessons)
    public int AdcCsPin { get; set; } = 17;
    public int AdcClkPin { get; set; } = 18;
    public int AdcDioPin { get; set; } = 27;
    public int LightChannel { get; set; } = 0;
    public bool InvertLight { get; set; } = false;

    public int PollIntervalMs { get; set; } = 2000;   // DHT11 can't be read faster than ~1/s
    public int HistorySize { get; set; } = 1800;      // 1h at 2s interval
}
