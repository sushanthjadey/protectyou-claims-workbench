import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { IconComponent, IconName } from '../icon/icon.component';

export type AlertKind = 'info' | 'success' | 'warning' | 'error';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [IconComponent],
  selector: 'py-alert',
  styleUrl: './alert.component.scss',
  templateUrl: './alert.component.html',
})
export class AlertComponent {
  readonly kind = input<AlertKind>('info');
  readonly title = input<string>();
  readonly icon = computed<IconName>(() =>
    this.kind() === 'success' ? 'check' : this.kind() === 'error' ? 'shield' : 'file-check',
  );
  readonly role = computed(() => (this.kind() === 'error' ? 'alert' : 'status'));
}
