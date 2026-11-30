import appJson from '../../../app.json';
import easJson from '../../../eas.json';

type BuildProfile = { extends?: string; distribution?: string; environment?: string; autoIncrement?: boolean; android?: { buildType?: string }; env?: Record<string, string> };
type EasConfig = { cli: { appVersionSource?: string }; build: Record<string, BuildProfile> };

describe('Build de release Android (spec 0029)', () => {
  const eas = easJson as EasConfig;

  it('has an internal APK profile that builds with the production environment', () => {
    expect(eas.build['production-apk']).toMatchObject({
      extends: 'production',
      distribution: 'internal',
      environment: 'production',
      android: { buildType: 'apk' },
    });
  });

  it('counts versions in EAS so every release build gets a new versionCode', () => {
    expect(eas.cli.appVersionSource).toBe('remote');
    expect(eas.build['production-apk'].autoIncrement).toBe(true);
  });

  it('keeps secrets and development addresses out of the build profiles and the app config', () => {
    const text = JSON.stringify(eas) + JSON.stringify(appJson);

    expect(text).not.toMatch(/service[_-]?role/i);
    expect(text).not.toMatch(/http:\/\//);
    expect(text).not.toMatch(/localhost|192\.168\./);
    for (const profile of ['production', 'production-apk']) {
      expect(Object.keys(eas.build[profile].env ?? {}).filter((name) => !name.startsWith('EXPO_PUBLIC_'))).toEqual([]);
    }
  });

  it('opens reelix:// links on Android', () => {
    expect(appJson.expo.scheme).toBe('reelix');
  });
});

describe('Plugin de tráfego em claro', () => {
  const plugin = jest.requireActual<(config: Record<string, unknown>) => { mods?: { android?: { manifest?: unknown } } }>(
    '../../../plugins/withDevelopmentCleartextTraffic',
  );
  const previous = process.env.APP_VARIANT;

  afterEach(() => {
    if (previous === undefined) {
      delete process.env.APP_VARIANT;
    } else {
      process.env.APP_VARIANT = previous;
    }
  });

  it.each([undefined, 'production', 'preview'])('leaves the config untouched when APP_VARIANT is %s', (variant) => {
    if (variant === undefined) {
      delete process.env.APP_VARIANT;
    } else {
      process.env.APP_VARIANT = variant;
    }
    const config = { name: 'Reelix' };

    expect(plugin(config)).toBe(config);
  });

  it('only registers the cleartext change for the development variant', () => {
    process.env.APP_VARIANT = 'development';

    const result = plugin({ name: 'Reelix' });

    expect(result.mods?.android?.manifest).toBeDefined();
  });
});
