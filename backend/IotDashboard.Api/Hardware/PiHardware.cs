using System.Device.Gpio;
using Iot.Device.DHTxx;
using Microsoft.Extensions.Options;

namespace IotDashboard.Api.Hardware;

public sealed class PiHardware : IHardware
{
    private readonly HardwareOptions _o;
    private readonly ILogger<PiHardware> _log;
    private readonly GpioController _gpio = new();
    private readonly Dht11 _dht;
    private readonly Adc0834 _adc;
    private readonly object _lock = new();

    // DHT11 fails a read now and then; keep the last good values
    private double? _lastTemp, _lastHumidity;
    private bool _led, _relay;

    public PiHardware(IOptions<HardwareOptions> options, ILogger<PiHardware> log)
    {
        _o = options.Value;
        _log = log;

        _gpio.OpenPin(_o.PirPin, PinMode.Input);
        _gpio.OpenPin(_o.LedPin, PinMode.Output);
        _gpio.Write(_o.LedPin, PinValue.Low);
        _gpio.OpenPin(_o.RelayPin, PinMode.Output);
        _gpio.Write(_o.RelayPin, RelayValue(false));

        _dht = new Dht11(_o.DhtPin, gpioController: _gpio, shouldDispose: false);
        _adc = new Adc0834(_gpio, _o.AdcCsPin, _o.AdcClkPin, _o.AdcDioPin);

        _log.LogInformation("GPIO hardware initialised");
    }

    public SensorReading Read()
    {
        lock (_lock)
        {
            if (_dht.TryReadTemperature(out var t) && _dht.TryReadHumidity(out var h))
            {
                _lastTemp = Math.Round(t.DegreesCelsius, 1);
                _lastHumidity = Math.Round(h.Percent, 1);
            }
            else
            {
                _log.LogDebug("DHT11 read failed, keeping last value");
            }

            int? light = _adc.Read(_o.LightChannel);
            if (light is not null && _o.InvertLight) light = 255 - light;

            bool motion = _gpio.Read(_o.PirPin) == PinValue.High;

            return new SensorReading(
                DateTimeOffset.UtcNow,
                _lastTemp,
                _lastHumidity,
                light,
                light is null ? null : Math.Round(light.Value / 255.0 * 100, 1),
                motion);
        }
    }

    public DeviceState GetDeviceState()
    {
        lock (_lock) return new DeviceState(_led, _relay);
    }

    public DeviceState SetDevice(DeviceKind kind, bool on)
    {
        lock (_lock)
        {
            switch (kind)
            {
                case DeviceKind.Led:
                    _gpio.Write(_o.LedPin, on ? PinValue.High : PinValue.Low);
                    _led = on;
                    break;
                case DeviceKind.Relay:
                    _gpio.Write(_o.RelayPin, RelayValue(on));
                    _relay = on;
                    break;
            }
            return new DeviceState(_led, _relay);
        }
    }

    private PinValue RelayValue(bool on) => on ^ _o.RelayActiveLow ? PinValue.High : PinValue.Low;

    public void Dispose()
    {
        _dht.Dispose();
        _gpio.Dispose();
    }
}
