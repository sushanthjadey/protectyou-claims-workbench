import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [],
  selector: 'py-status-badge',
  styleUrl: './status-badge.component.scss',
  templateUrl: './status-badge.component.html',
})
export class StatusBadgeComponent {
  readonly status = input.required<string>();
  readonly label = computed(() => this.status().replace(/([a-z])([A-Z])/g, '$1 $2'));
  readonly tone = computed(() => {
    switch (this.status().toLowerCase()) {
      case 'reported':
        return 'info';
      case 'approved':
      case 'settled':
      case 'closed':
        return 'success';
      case 'declined':
        return 'danger';
      case 'underreview':
      case 'awaitinginformation':
        return 'warning';
      default:
        return 'neutral';
    }
  });
}
