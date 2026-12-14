import { claimTypeIcon } from './claim-type-icon';

describe('claimTypeIcon', () => {
  it('maps supported claim types to recognizable icons', () => {
    expect(claimTypeIcon('Property')).toBe('home');
    expect(claimTypeIcon('Motor')).toBe('car');
    expect(claimTypeIcon('Liability')).toBe('scale');
    expect(claimTypeIcon('Personal Accident')).toBe('person');
  });

  it('uses the general claims icon for unknown or missing types', () => {
    expect(claimTypeIcon('Other')).toBe('briefcase');
    expect(claimTypeIcon(undefined)).toBe('briefcase');
  });
});
