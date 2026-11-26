import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { Sparkline } from './sparkline';
import { DeviceName, TelemetryService } from './telemetry.service';

@Component({
  selector: 'app-root',
  imports: [Sparkline, DecimalPipe, DatePipe],
  templateUrl: './app.html',
  styleUrl: './app.css',
})
export class App implements OnInit {
  protected readonly telemetry = inject(TelemetryService);
  protected readonly error = signal<string | null>(null);
  protected readonly busy = signal<DeviceName | null>(null);

  protected readonly latest = this.telemetry.latest;
  protected readonly temps = computed(() => this.telemetry.readings().map((r) => r.temperatureC));
  protected readonly humidity = computed(() => this.telemetry.readings().map((r) => r.humidityPercent));
  protected readonly light = computed(() => this.telemetry.readings().map((r) => r.lightPercent));
  protected readonly lastMotion = computed(() => {
    const all = this.telemetry.readings();
    for (let i = all.length - 1; i >= 0; i--) if (all[i].motion) return all[i].timestamp;
    return null;
  });

  async ngOnInit() {
    try {
      await this.telemetry.start();
    } catch (e) {
      this.error.set('Could not reach the Pi API. Is the backend running?');
      console.error(e);
    }
  }

  async toggle(name: DeviceName) {
    this.busy.set(name);
    try {
      await this.telemetry.setDevice(name, !this.telemetry.devices()[name]);
    } finally {
      this.busy.set(null);
    }
  }
}
