import { Component, computed, input } from '@angular/core';

/** Tiny dependency-free SVG line chart. Swap for ngx-charts / Chart.js when you want axes. */
@Component({
  selector: 'app-sparkline',
  template: `
    <svg [attr.viewBox]="'0 0 ' + width + ' ' + height" preserveAspectRatio="none">
      @if (points()) {
        <polyline [attr.points]="points()" fill="none" stroke="currentColor" stroke-width="2"
                  vector-effect="non-scaling-stroke" />
      }
    </svg>
  `,
  styles: `svg { width: 100%; height: 48px; display: block; }`,
})
export class Sparkline {
  readonly values = input.required<(number | null)[]>();
  protected readonly width = 300;
  protected readonly height = 48;

  protected readonly points = computed(() => {
    const v = this.values().filter((x): x is number => x !== null);
    if (v.length < 2) return '';
    const min = Math.min(...v);
    const max = Math.max(...v);
    const range = max - min || 1;
    return v
      .map((y, i) => {
        const px = (i / (v.length - 1)) * this.width;
        const py = this.height - 4 - ((y - min) / range) * (this.height - 8);
        return `${px.toFixed(1)},${py.toFixed(1)}`;
      })
      .join(' ');
  });
}
