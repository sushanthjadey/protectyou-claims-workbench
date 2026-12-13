import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

export type IconName =
  | 'arrow-right'
  | 'briefcase'
  | 'check'
  | 'chevron-right'
  | 'close'
  | 'file-check'
  | 'menu'
  | 'search'
  | 'shield';

const iconPaths: Record<IconName, readonly string[]> = {
  'arrow-right': ['M5 12h14', 'm12 5 7 7-7 7'],
  briefcase: [
    'M3.5 8.5h17v10a2 2 0 0 1-2 2h-13a2 2 0 0 1-2-2z',
    'M8 8.5V6a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2.5',
    'M3.5 12h17',
  ],
  check: ['m5 12 4 4L19 6'],
  'chevron-right': ['m9 18 6-6-6-6'],
  close: ['M18 6 6 18', 'm6 6 12 12'],
  'file-check': [
    'M13 3H6a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V10z',
    'M13 3v7h7',
    'm8 15 2.5 2.5L16 12',
  ],
  menu: ['M4 6h16', 'M4 12h16', 'M4 18h16'],
  search: ['m21 21-4.4-4.4', 'M19 10.5a8.5 8.5 0 1 1-17 0 8.5 8.5 0 0 1 17 0Z'],
  shield: ['M12 22s8-4 8-11V5l-8-3-8 3v6c0 7 8 11 8 11Z', 'm9 12 2 2 4-4'],
};

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [],
  selector: 'py-icon',
  styleUrl: './icon.component.scss',
  templateUrl: './icon.component.html',
})
export class IconComponent {
  readonly name = input<IconName>('briefcase');
  readonly label = input<string | null>(null);
  readonly paths = computed(() => iconPaths[this.name()]);
}
