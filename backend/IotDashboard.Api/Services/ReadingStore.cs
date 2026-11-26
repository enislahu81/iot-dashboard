using Microsoft.Extensions.Options;

namespace IotDashboard.Api.Services;

/// <summary>In-memory ring buffer of recent readings. Swap for SQLite/InfluxDB when you want persistence.</summary>
public sealed class ReadingStore(IOptions<HardwareOptions> options)
{
    private readonly int _capacity = options.Value.HistorySize;
    private readonly Queue<SensorReading> _items = new();
    private readonly object _lock = new();

    public SensorReading? Latest { get; private set; }

    public void Add(SensorReading reading)
    {
        lock (_lock)
        {
            _items.Enqueue(reading);
            while (_items.Count > _capacity) _items.Dequeue();
            Latest = reading;
        }
    }

    public IReadOnlyList<SensorReading> Since(DateTimeOffset from)
    {
        lock (_lock) return _items.Where(r => r.Timestamp >= from).ToList();
    }
}
