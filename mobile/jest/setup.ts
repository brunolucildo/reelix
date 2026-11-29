// Runs before every test file (spec 0022, R3 to R5): fake network, in-memory native modules and
// a controllable Supabase session. Nothing here talks to a real service.
import { configure } from '@testing-library/react-native';

import { installFakeFetch, resetFakeFetch } from '@/test-utils/fake-fetch';
import { clearTestQueryClients } from '@/test-utils/render';
import { resetRouter } from '@/test-utils/router-mock';
import { resetTestSession } from '@/test-utils/supabase-mock';

jest.mock('@/services/supabase', () => jest.requireActual('@/test-utils/supabase-mock'));
jest.mock('expo-router', () => jest.requireActual('@/test-utils/router-mock'));

// No app scheme exists in Jest; deep links are built as the app would with scheme "reelix".
jest.mock('expo-linking', () => ({
  ...jest.requireActual('expo-linking'),
  createURL: (path: string, options?: { queryParams?: Record<string, string> }) => {
    const query = new URLSearchParams(options?.queryParams ?? {}).toString();
    return `reelix://${path.replace(/^\//, '')}${query ? `?${query}` : ''}`;
  },
}));

jest.mock('expo-secure-store', () => {
  const store = new Map<string, string>();
  return {
    getItemAsync: jest.fn(async (key: string) => store.get(key) ?? null),
    setItemAsync: jest.fn(async (key: string, value: string) => {
      store.set(key, value);
    }),
    deleteItemAsync: jest.fn(async (key: string) => {
      store.delete(key);
    }),
  };
});

jest.mock('expo-notifications', () => ({
  getPermissionsAsync: jest.fn(async () => ({ status: 'undetermined' })),
  requestPermissionsAsync: jest.fn(async () => ({ status: 'denied' })),
  getExpoPushTokenAsync: jest.fn(async () => ({ data: 'ExponentPushToken[test]' })),
  setNotificationHandler: jest.fn(),
  addNotificationResponseReceivedListener: jest.fn(() => ({ remove: jest.fn() })),
  getLastNotificationResponseAsync: jest.fn(async () => null),
}));

jest.mock('react-native-safe-area-context', () => jest.requireActual('react-native-safe-area-context/jest/mock').default);

// Coverage instrumentation slows rendering; findBy/waitFor wait up to 3 s instead of 1 s.
configure({ asyncUtilTimeout: 3000 });

installFakeFetch();

afterEach(() => {
  clearTestQueryClients();
  resetFakeFetch();
  resetTestSession();
  resetRouter();
});
