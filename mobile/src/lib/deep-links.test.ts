import { NOT_FOUND_LINK_PATH, redirectIncomingLink, resolveDeepLink } from '@/lib/deep-links';

const ACCOUNT_ID = '0b9f3c1e-6d7a-4f0e-8a51-2f6b8d3c9e47';

describe('resolveDeepLink', () => {
  it.each([
    ['reelix://title/tmdb/movie/603', '/title/tmdb/movie/603'],
    ['reelix://title/tmdb/series/1399', '/title/tmdb/series/1399'],
    ['reelix://title/omdb/movie/tt0133093', '/title/omdb/movie/tt0133093'],
    [`reelix://social-profile/${ACCOUNT_ID}`, `/social-profile/${ACCOUNT_ID}`],
    [`reelix://social-profile/${ACCOUNT_ID.toUpperCase()}`, `/social-profile/${ACCOUNT_ID}`],
    ['reelix://social', '/social'],
    ['reelix://notifications', '/notifications'],
    ['reelix://social/', '/social'],
    ['/title/tmdb/movie/603', '/title/tmdb/movie/603'],
    ['https://localhost:8087/title/tmdb/movie/603?x=1#y', '/title/tmdb/movie/603'],
    ['reelix://title/tmdb/movie/603?utm=x', '/title/tmdb/movie/603'],
  ])('opens %s at %s', (link, path) => {
    expect(resolveDeepLink(link)).toEqual({ kind: 'destination', path });
  });

  it('keeps the credentials of the authentication callback untouched', () => {
    expect(resolveDeepLink('reelix://auth/callback?code=abc&flow=signup')).toEqual({
      kind: 'auth',
      path: '/auth/callback?code=abc&flow=signup',
    });
    expect(resolveDeepLink('reelix://auth/callback#access_token=a&refresh_token=b&type=recovery')).toEqual({
      kind: 'auth',
      path: '/auth/callback#access_token=a&refresh_token=b&type=recovery',
    });
  });

  it.each(['reelix://', 'reelix:///', '/', ''])('treats %j as the app root', (link) => {
    expect(resolveDeepLink(link)).toEqual({ kind: 'root', path: '/' });
  });

  it.each([
    'reelix://qualquer/coisa',
    'reelix://title/xyz/movie/1',
    'reelix://title/tmdb/podcast/1',
    'reelix://title/tmdb/movie',
    'reelix://title/tmdb/movie/..',
    'reelix://title/tmdb/movie/%2e%2e',
    'reelix://title/tmdb/movie/1%2F2',
    'reelix://title/tmdb/movie/a b',
    'reelix://title/tmdb/movie/603/extra',
    'reelix://social-profile/nao-e-guid',
    'reelix://social-profile',
    'reelix://account',
    'reelix://settings',
    'reelix://auth/reset-password',
    'reelix://%E0%A4%A',
    'javascript:alert(1)',
    'texto sem rota',
  ])('rejects %s', (link) => {
    expect(resolveDeepLink(link)).toBeNull();
  });

  it('rejects a missing link', () => {
    expect(resolveDeepLink(null)).toBeNull();
    expect(resolveDeepLink(undefined)).toBeNull();
  });
});

describe('redirectIncomingLink', () => {
  it('rewrites valid links to the internal route', () => {
    expect(redirectIncomingLink('reelix://title/tmdb/movie/603')).toBe('/title/tmdb/movie/603');
    expect(redirectIncomingLink('reelix://auth/callback?code=abc')).toBe('/auth/callback?code=abc');
  });

  it('sends anything else to a route that does not exist, so the not found screen opens', () => {
    expect(redirectIncomingLink('reelix://title/xyz/movie/1')).toBe(NOT_FOUND_LINK_PATH);
    expect(redirectIncomingLink('reelix://settings')).toBe(NOT_FOUND_LINK_PATH);
  });

  it('keeps the root and the development client launcher out of the not found screen', () => {
    expect(redirectIncomingLink('/')).toBe('/');
    expect(redirectIncomingLink('reelix://')).toBe('/');
    expect(redirectIncomingLink('exp+reelix://expo-development-client/?url=http%3A%2F%2F192.168.0.2%3A8081')).toBe('/');
  });
});
