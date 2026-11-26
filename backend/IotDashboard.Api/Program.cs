using IotDashboard.Api;
using IotDashboard.Api.Hardware;
using IotDashboard.Api.Hubs;
using IotDashboard.Api.Services;
using Microsoft.AspNetCore.SignalR;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<HardwareOptions>(builder.Configuration.GetSection("Hardware"));

bool useFake = builder.Configuration.GetValue<bool>("Hardware:UseFake") || !OperatingSystem.IsLinux();
if (useFake)
    builder.Services.AddSingleton<IHardware, FakeHardware>();
else
    builder.Services.AddSingleton<IHardware, PiHardware>();

builder.Services.AddSingleton<ReadingStore>();
builder.Services.AddHostedService<SensorPoller>();
builder.Services.AddSignalR();

var app = builder.Build();

app.Logger.LogInformation("Hardware mode: {Mode}", useFake ? "FAKE" : "GPIO");

// Serves the built Angular app from wwwroot in production
app.UseDefaultFiles();
app.UseStaticFiles();

var api = app.MapGroup("/api");

api.MapGet("/readings/latest", (ReadingStore store) =>
    store.Latest is { } r ? Results.Ok(r) : Results.NoContent());

api.MapGet("/readings", (ReadingStore store, int? minutes) =>
    store.Since(DateTimeOffset.UtcNow.AddMinutes(-(minutes ?? 15))));

api.MapGet("/devices", (IHardware hw) => hw.GetDeviceState());

api.MapPut("/devices/{name}", async (
    string name,
    SetDeviceRequest req,
    IHardware hw,
    IHubContext<TelemetryHub, ITelemetryClient> hub) =>
{
    if (!Enum.TryParse<DeviceKind>(name, ignoreCase: true, out var kind))
        return Results.NotFound($"Unknown device '{name}'. Use 'led' or 'relay'.");

    var state = hw.SetDevice(kind, req.On);
    await hub.Clients.All.DeviceState(state); // keep every open dashboard in sync
    return Results.Ok(state);
});

app.MapHub<TelemetryHub>("/hubs/telemetry");
app.MapFallbackToFile("index.html");

app.Run();
