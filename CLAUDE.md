# CLAUDE.md — Pi IoT Dashboard

## Context
- Owner: experienced .NET / Angular developer. Keep answers direct and practical.
- Hardware: Raspberry Pi 4 Model B (64-bit Raspberry Pi OS) + SunFounder Da Vinci kit.
- Workflow: develop on laptop with fake hardware; deploy/test on the Pi over SSH (VS Code Remote-SSH).
- Started in a claude.ai chat; this repo is the handoff point. See README.md for wiring, run and deploy steps.

## Stack
- `backend/IotDashboard.Api` — ASP.NET Core 10 minimal API, SignalR hub `/hubs/telemetry`, `SensorPoller` BackgroundService (2s), in-memory `ReadingStore`.
  - `Hardware/PiHardware.cs` — real GPIO via System.Device.Gpio / Iot.Device.Bindings 3.2.0 (DHT11, PIR, LED, relay).
  - `Hardware/Adc0834.cs` — bit-banged ADC0834 driver, ported from SunFounder's ADC0834.py (photoresistor on CH0).
  - `Hardware/FakeHardware.cs` — used automatically when not on Linux, or with `Hardware:UseFake=true`.
- `frontend` — Angular 22 standalone, zoneless, signals. `telemetry.service.ts` (HTTP + @microsoft/signalr), `sparkline.ts` (SVG, no chart lib). Dev proxy in `proxy.conf.json`.
- `deploy/iot-dashboard.service` — systemd unit, self-contained linux-arm64 publish.

## Status
- Frontend: `npx ng build` passes.
- Backend: `dotnet build` passes (0 warnings, 0 errors) with .NET SDK 10.0.404 and Iot.Device.Bindings 3.2.0.
- Not yet tested on real hardware.

## Pins (BCM, configurable in appsettings.json)
DHT11=22, PIR=23, LED=24, Relay=25, ADC0834 CS/CLK/DIO=17/18/27.

## Next steps (agreed ideas, not started)
1. Get the backend compiling and verify on the Pi with real sensors.
2. Persist readings (SQLite via EF Core) and add 24h/7d charts.
3. Rules engine BackgroundService (e.g. motion + dark → LED for 60s; temp > 28°C → relay).
4. Telegram alerts, MQTT/Home Assistant, API key on PUT /devices.

## Commands
- Backend dev: `cd backend/IotDashboard.Api && dotnet run` (http://localhost:5000)
- Frontend dev: `cd frontend && npm install && npx ng serve` (http://localhost:4200)
- Publish: `dotnet publish -c Release -r linux-arm64 --self-contained -o ../../publish`
