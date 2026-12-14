import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

export type IconName =
  | 'arrow-right'
  | 'briefcase'
  | 'chart'
  | 'car'
  | 'calendar'
  | 'check'
  | 'chevron-right'
  | 'chevron-left'
  | 'clock'
  | 'close'
  | 'download'
  | 'file-check'
  | 'file'
  | 'grid'
  | 'home'
  | 'message'
  | 'menu'
  | 'person'
  | 'search'
  | 'scale'
  | 'settings'
  | 'sort'
  | 'shield';

const iconPaths: Record<IconName, readonly string[]> = {
  'arrow-right': ['M5 12h14', 'm12 5 7 7-7 7'],
  car: ['M5 17h14l1-5-2-5H6l-2 5z', 'M5 12h14', 'M7 17v2', 'M17 17v2', 'M7 14h.01', 'M17 14h.01'],
  briefcase: [
    'M3.5 8.5h17v10a2 2 0 0 1-2 2h-13a2 2 0 0 1-2-2z',
    'M8 8.5V6a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2.5',
    'M3.5 12h17',
  ],
  chart: ['M3 3v18h18', 'M8 16v-4', 'M13 16V8', 'M18 16V5'],
  calendar: ['M8 2v4', 'M16 2v4', 'M3 10h18', 'M5 4h14a2 2 0 0 1 2 2v14H3V6a2 2 0 0 1 2-2Z'],
  check: ['m5 12 4 4L19 6'],
  'chevron-left': ['m15 18-6-6 6-6'],
  'chevron-right': ['m9 18 6-6-6-6'],
  clock: ['M12 8v4l3 2', 'M21 12a9 9 0 1 1-18 0 9 9 0 0 1 18 0Z'],
  close: ['M18 6 6 18', 'm6 6 12 12'],
  download: ['M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4', 'm7 10 5 5 5-5', 'M12 15V3'],
  file: ['M13 3H6a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V10z', 'M13 3v7h7'],
  grid: ['M3 3h7v7H3z', 'M14 3h7v7h-7z', 'M14 14h7v7h-7z', 'M3 14h7v7H3z'],
  home: ['M3 10.5 12 3l9 7.5', 'M5 9v12h14V9', 'M9 21v-7h6v7'],
  'file-check': [
    'M13 3H6a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V10z',
    'M13 3v7h7',
    'm8 15 2.5 2.5L16 12',
  ],
  menu: ['M4 6h16', 'M4 12h16', 'M4 18h16'],
  person: ['M20 21a8 8 0 0 0-16 0', 'M12 13a4 4 0 1 0 0-8 4 4 0 0 0 0 8Z'],
  message: [
    'M21 11.5a8.4 8.4 0 0 1-.9 3.8 8.5 8.5 0 0 1-7.6 4.7 8.4 8.4 0 0 1-3.8-.9L3 21l1.9-5.7a8.4 8.4 0 0 1-.9-3.8A8.5 8.5 0 0 1 8.7 3.9a8.4 8.4 0 0 1 3.8-.9h.5a8.5 8.5 0 0 1 8 8z',
  ],
  search: ['m21 21-4.4-4.4', 'M19 10.5a8.5 8.5 0 1 1-17 0 8.5 8.5 0 0 1 17 0Z'],
  scale: [
    'm16 16 3-8 3 8c-1.2 1.2-4.8 1.2-6 0Z',
    'm2 16 3-8 3 8c-1.2 1.2-4.8 1.2-6 0Z',
    'M7 21h10',
    'M12 3v18',
    'm3 7 9-4 9 4',
  ],
  settings: [
    'M12 8a4 4 0 1 0 0 8 4 4 0 0 0 0-8Z',
    'M12 2v2',
    'M12 20v2',
    'm4.93 4.93 1.41 1.41',
    'm17.66 17.66 1.41 1.41',
    'M2 12h2',
    'M20 12h2',
    'm4.93 19.07 1.41-1.41',
    'm17.66 6.34 1.41-1.41',
  ],
  shield: ['M12 22s8-4 8-11V5l-8-3-8 3v6c0 7 8 11 8 11Z', 'm9 12 2 2 4-4'],
  sort: ['M3 6h18', 'M6 12h12', 'M10 18h4'],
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
