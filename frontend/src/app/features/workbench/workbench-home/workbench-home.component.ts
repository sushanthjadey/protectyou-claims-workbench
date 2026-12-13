import { ChangeDetectionStrategy, Component } from '@angular/core';
import { BreadcrumbsComponent } from '../../../shared/ui/breadcrumbs/breadcrumbs.component';
import { EmptyStateComponent } from '../../../shared/ui/empty-state/empty-state.component';
import { PageHeaderComponent } from '../../../shared/ui/page-header/page-header.component';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [BreadcrumbsComponent, EmptyStateComponent, PageHeaderComponent],
  selector: 'py-workbench-home',
  styleUrl: './workbench-home.component.scss',
  templateUrl: './workbench-home.component.html',
})
export class WorkbenchHomeComponent {
  protected readonly breadcrumbs = [{ label: 'My caseload' }];
}
