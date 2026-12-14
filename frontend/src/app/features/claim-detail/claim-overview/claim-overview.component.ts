import { CurrencyPipe, DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { AlertComponent } from '../../../shared/ui/alert/alert.component';
import { claimTypeIcon } from '../../../shared/ui/icon/claim-type-icon';
import { IconComponent } from '../../../shared/ui/icon/icon.component';
import { ClaimDetailStore } from '../claim-detail.store';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [AlertComponent, CurrencyPipe, DatePipe, IconComponent],
  selector: 'py-claim-overview',
  styleUrl: './claim-overview.component.scss',
  templateUrl: './claim-overview.component.html',
})
export class ClaimOverviewComponent {
  protected readonly store = inject(ClaimDetailStore);
  protected readonly claimIcon = claimTypeIcon;
}
