# Pi IoT Dashboard

Raspberry Pi 4 + SunFounder Da Vinci kit → ASP.NET Core 10 API (GPIO + SignalR) → Angular dashboard.

```
[DHT11] [PIR] [Photoresistor→ADC0834]      [LED] [Relay]
      \    |    /                              ^     ^
   SensorPoller (BackgroundService, every 2s)  |     |
        |-> ReadingStore (ring buffer, 1h)     |     |
        '-> SignalR /hubs/telemetry ---> Angular <---'  PUT /api/devices/{led|relay}
```

## Wiring (BCM numbering — all configurable in `appsettings.json`)

| Part | Pin | Notes |
|---|---|---|
| DHT11 data | GPIO22 | Kit lesson uses GPIO17; moved because the ADC uses 17 |
| PIR out | GPIO23 | Adjust the two PIR pots: sensitivity + hold time |
| LED (+220Ω) | GPIO24 | |
| Relay IN | GPIO25 | Set `RelayActiveLow: true` if it switches inverted |
| ADC0834 CS / CLK / DIO | GPIO17 / 18 / 27 | Same as kit lessons |
| Photoresistor | ADC CH0 | Voltage divider w/ 10kΩ, as in lesson 2.2.2. `InvertLight` if bright = low |

Power everything from 3.3V (not 5V) unless the module needs 5V (relay). The DHT11 and PIR modules work fine on 3.3V.

## Run on your laptop (fake sensors)

Not on Linux → fake hardware is used automatically.

```bash
cd backend/IotDashboard.Api && dotnet run        # http://localhost:5000
cd frontend && npm install && npx ng serve        # http://localhost:4200 (proxies /api + /hubs)
```

## Run on the Pi

Use 64-bit Raspberry Pi OS. You don't need .NET on the Pi — publish self-contained from your machine:

```bash
# 1. build frontend into the API's wwwroot
cd frontend && npx ng build
rm -rf ../backend/IotDashboard.Api/wwwroot && cp -r dist/frontend/browser ../backend/IotDashboard.Api/wwwroot

# 2. publish for ARM64
cd ../backend/IotDashboard.Api
dotnet publish -c Release -r linux-arm64 --self-contained -o ../../publish

# 3. copy + run
scp -r ../../publish/* pi@raspberrypi.local:/home/pi/iot-dashboard/
ssh pi@raspberrypi.local 'chmod +x ~/iot-dashboard/IotDashboard.Api && ~/iot-dashboard/IotDashboard.Api'
```

Open `http://raspberrypi.local:5000`.

To develop the frontend against the real Pi, change `target` in `frontend/proxy.conf.json` to `http://raspberrypi.local:5000`.

### Start on boot

```bash
sudo cp deploy/iot-dashboard.service /etc/systemd/system/
sudo systemctl daemon-reload && sudo systemctl enable --now iot-dashboard
journalctl -u iot-dashboard -f
```

The user must be in the `gpio` group (`pi` is by default).

## API

| Method | Route | |
|---|---|---|
| GET | `/api/readings/latest` | 204 until the first poll |
| GET | `/api/readings?minutes=15` | history from the ring buffer |
| GET | `/api/devices` | `{ led, relay }` |
| PUT | `/api/devices/led` · `/api/devices/relay` | body `{ "on": true }`, broadcasts to all clients |
| WS | `/hubs/telemetry` | events `Reading`, `DeviceState` |

## Known quirks

- **DHT11 flakiness:** reading the DHT11 from Linux user-space misses reads now and then because of timing. The API keeps the last good value. If it's failing constantly, use the kernel driver: add `dtoverlay=dht11,gpiopin=22` to `/boot/firmware/config.txt` and read `/sys/bus/iio/devices/iio:device0/in_temp_input`.
- **ADC0834** is bit-banged in `Hardware/Adc0834.cs`, ported from SunFounder's Python. If the frames don't match, the read returns `null` instead of a wrong value.

## Next steps

1. **Persistence:** swap `ReadingStore` for SQLite (EF Core) or InfluxDB, and add a 24h/7d chart.
2. **Rules engine:** for example, "motion + dark → LED on for 60s", or "temp > 28°C → relay on (fan)". This fits as a second `BackgroundService`.
3. **Alerts:** send a Telegram bot message when there's motion while you're away.
4. **MQTT:** publish readings so Home Assistant picks them up.
5. **Auth:** put a simple API key on `PUT /devices` before you expose the Pi outside your LAN.
6. **More kit sensors:** MPU6050 (`Iot.Device.Mpu6050`), ultrasonic (`Iot.Device.Hcsr04`), LCD1602 showing the IP address and temperature on boot.
