using System.Device.Gpio;
using System.Diagnostics;

namespace IotDashboard.Api.Hardware;

/// <summary>
/// Bit-banged driver for the ADC0834 8-bit ADC shipped with the SunFounder Da Vinci kit.
/// Ported from SunFounder's ADC0834.py (there is no ready-made Iot.Device binding for this chip).
/// </summary>
public sealed class Adc0834
{
    private readonly GpioController _gpio;
    private readonly int _cs, _clk, _dio;

    public Adc0834(GpioController gpio, int csPin, int clkPin, int dioPin)
    {
        _gpio = gpio;
        _cs = csPin;
        _clk = clkPin;
        _dio = dioPin;

        _gpio.OpenPin(_cs, PinMode.Output);
        _gpio.Write(_cs, PinValue.High);
        _gpio.OpenPin(_clk, PinMode.Output);
        _gpio.Write(_clk, PinValue.Low);
        _gpio.OpenPin(_dio, PinMode.Output);
    }

    /// <summary>Reads channel 0-3. Returns 0-255, or null if the MSB/LSB frames disagree (noise).</summary>
    public int? Read(int channel)
    {
        if (channel is < 0 or > 3) throw new ArgumentOutOfRangeException(nameof(channel));

        int odd = channel & 1;
        int sel = (channel >> 1) & 1;

        _gpio.SetPinMode(_dio, PinMode.Output);
        _gpio.Write(_cs, PinValue.Low);

        ClockOut(1);   // start bit
        ClockOut(1);   // single-ended mode
        ClockOut(odd); // ODD/SIGN
        ClockOut(sel); // SELECT

        _gpio.Write(_clk, PinValue.Low); // MUX settling
        Delay();

        // MSB-first frame
        int msbFirst = 0;
        for (int i = 0; i < 8; i++)
        {
            _gpio.Write(_clk, PinValue.High); Delay();
            _gpio.Write(_clk, PinValue.Low); Delay();
            if (i == 0) _gpio.SetPinMode(_dio, PinMode.Input);
            msbFirst = (msbFirst << 1) | ReadBit();
        }

        // LSB-first frame (chip repeats the value, used as a checksum)
        int lsbFirst = 0;
        for (int i = 0; i < 8; i++)
        {
            lsbFirst |= ReadBit() << i;
            _gpio.Write(_clk, PinValue.High); Delay();
            _gpio.Write(_clk, PinValue.Low); Delay();
        }

        _gpio.Write(_cs, PinValue.High);
        _gpio.SetPinMode(_dio, PinMode.Output);

        return msbFirst == lsbFirst ? msbFirst : null;
    }

    private void ClockOut(int bit)
    {
        _gpio.Write(_clk, PinValue.Low);
        _gpio.Write(_dio, bit == 1 ? PinValue.High : PinValue.Low);
        Delay();
        _gpio.Write(_clk, PinValue.High);
        Delay();
    }

    private int ReadBit() => _gpio.Read(_dio) == PinValue.High ? 1 : 0;

    // ~2µs busy-wait (Thread.Sleep is far too coarse)
    private static void Delay()
    {
        long start = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(start).Ticks < 20) { }
    }
}
