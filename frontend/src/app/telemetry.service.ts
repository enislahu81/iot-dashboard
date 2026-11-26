import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import * as signalR from '@microsoft/signalr';
import { firstValueFrom } from 'rxjs';

export interface SensorReading {
  timestamp: string;
  temperatureC: number | null;
  humidityPercent: number | null;
  lightRaw: number | null;
  lightPercent: number | null;
  motion: boolean;
}

export interface DeviceState {
  led: boolean;
  relay: boolean;
}

export type DeviceName = 'led' | 'relay';

@Injectable({ providedIn: 'root' })
export class TelemetryService {
  private readonly http = inject(HttpClient);
  private readonly maxPoints = 300; // 10 min at 2s

  private readonly hub = new signalR.HubConnectionBuilder()
    .withUrl('/hubs/telemetry')
    .withAutomaticReconnect()
    .build();

  readonly readings = signal<SensorReading[]>([]);
  readonly devices = signal<DeviceState>({ led: false, relay: false });
  readonly connected = signal(false);
  readonly latest = computed(() => this.readings().at(-1));

  async start(): Promise<void> {
    this.hub.on('Reading', (r: SensorReading) =>
      this.readings.update((all) => [...all.slice(-(this.maxPoints - 1)), r]),
    );
    this.hub.on('DeviceState', (s: DeviceState) => this.devices.set(s));
    this.hub.onreconnecting(() => this.connected.set(false));
    this.hub.onreconnected(() => this.connected.set(true));
    this.hub.onclose(() => this.connected.set(false));

    const [history, devices] = await Promise.all([
      firstValueFrom(this.http.get<SensorReading[]>('/api/readings?minutes=10')),
      firstValueFrom(this.http.get<DeviceState>('/api/devices')),
    ]);
    this.readings.set(history.slice(-this.maxPoints));
    this.devices.set(devices);

    await this.hub.start();
    this.connected.set(true);
  }

  async setDevice(name: DeviceName, on: boolean): Promise<void> {
    const state = await firstValueFrom(this.http.put<DeviceState>(`/api/devices/${name}`, { on }));
    this.devices.set(state);
  }
}
