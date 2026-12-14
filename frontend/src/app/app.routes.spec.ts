import { routes } from './app.routes';

describe('application routes', () => {
  const shellRoutes = routes.find((route) => route.path === '')?.children ?? [];

  it('exposes the claims work queue as a separate screen', () => {
    expect(shellRoutes.some((route) => route.path === 'claims')).toBe(true);
  });
});
