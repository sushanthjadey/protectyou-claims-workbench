import { ChangeDetectionStrategy, Component, input } from '@angular/core';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [],
  selector: 'py-loading-indicator',
  styleUrl: './loading-indicator.component.scss',
  templateUrl: './loading-indicator.component.html',
})
export class LoadingIndicatorComponent {
  readonly message = input('Loading');
}
