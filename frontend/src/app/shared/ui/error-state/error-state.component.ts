import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { IconComponent } from '../icon/icon.component';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [IconComponent],
  selector: 'py-error-state',
  styleUrl: './error-state.component.scss',
  templateUrl: './error-state.component.html',
})
export class ErrorStateComponent {
  readonly title = input('We could not load this information');
  readonly description = input('Try again. If the issue continues, contact your support team.');
  readonly retry = output<void>();
}
