using Microsoft.AspNetCore.SignalR;

namespace IotDashboard.Api.Hubs;

public interface ITelemetryClient
{
    Task Reading(SensorReading reading);
    Task DeviceState(DeviceState state);
}

/// <summary>Server -> client push only. Commands go through the REST API.</summary>
public sealed class TelemetryHub : Hub<ITelemetryClient>;
