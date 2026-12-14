import { IconName } from './icon.component';

export function claimTypeIcon(type: string | null | undefined): IconName {
  const normalized = type?.trim().toLowerCase() ?? '';

  if (normalized.includes('property') || normalized.includes('building')) return 'home';
  if (
    normalized.includes('motor') ||
    normalized.includes('vehicle') ||
    normalized.includes('auto')
  ) {
    return 'car';
  }
  if (normalized.includes('liability')) return 'scale';
  if (normalized.includes('accident') || normalized.includes('personal injury')) return 'person';

  return 'briefcase';
}
