using IotDashboard.Api.Hardware;
using IotDashboard.Api.Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;

namespace IotDashboard.Api.Services;

public sealed class SensorPoller(
    IHardware hardware,
    ReadingStore store,
    IHubContext<TelemetryHub, ITelemetryClient> hub,
    IOptions<HardwareOptions> options,
    ILogger<SensorPoller> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(options.Value.PollIntervalMs));
        do
        {
            try
            {
                // GPIO bit-banging is blocking; keep it off the request threads
                var reading = await Task.Run(hardware.Read, ct);
                store.Add(reading);
                await hub.Clients.All.Reading(reading);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogWarning(ex, "Sensor poll failed");
            }
        }
        while (await timer.WaitForNextTickAsync(ct));
    }
}
