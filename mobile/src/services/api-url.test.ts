/** The API address rules (spec 0022): HTTPS everywhere, plain HTTP only for local development. */
function loadApiUrl(url: string | undefined, isDev = true): string {
  const previous = process.env.EXPO_PUBLIC_API_URL;
  const previousDev = (globalThis as { __DEV__?: boolean }).__DEV__;
  if (url === undefined) delete process.env.EXPO_PUBLIC_API_URL;
  else process.env.EXPO_PUBLIC_API_URL = url;
  (globalThis as { __DEV__?: boolean }).__DEV__ = isDev;
  try {
    let value = '';
    jest.isolateModules(() => {
      value = jest.requireActual<typeof import('@/services/api-url')>('@/services/api-url').apiUrl ?? '';
    });
    return value;
  } finally {
    process.env.EXPO_PUBLIC_API_URL = previous;
    (globalThis as { __DEV__?: boolean }).__DEV__ = previousDev;
  }
}

describe('apiUrl', () => {
  it('requires a configured address', () => {
    expect(() => loadApiUrl(undefined)).toThrow('Configure EXPO_PUBLIC_API_URL');
    expect(() => loadApiUrl('   ')).toThrow('Configure EXPO_PUBLIC_API_URL');
  });

  it('accepts HTTPS in any build', () => {
    expect(loadApiUrl('https://api.example.com', false)).toBe('https://api.example.com');
  });

  it.each(['http://localhost:5035', 'http://127.0.0.1:5035', 'http://10.0.2.2:5035', 'http://192.168.0.10:5035', 'http://172.20.1.5:5035'])(
    'accepts %s only in development',
    (url) => {
      expect(loadApiUrl(url, true)).toBe(url);
      expect(() => loadApiUrl(url, false)).toThrow('must use HTTPS');
    },
  );

  it('rejects plain HTTP to a public host even in development', () => {
    expect(() => loadApiUrl('http://api.example.com', true)).toThrow('must use HTTPS');
    expect(() => loadApiUrl('http://172.32.0.1', true)).toThrow('must use HTTPS');
  });
});
