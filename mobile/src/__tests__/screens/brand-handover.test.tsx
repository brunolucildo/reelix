import { render, screen, waitFor } from '@testing-library/react-native';
import { useFonts } from 'expo-font';
import * as SplashScreen from 'expo-splash-screen';
import type { QueryClient } from '@tanstack/react-query';
import type { PropsWithChildren } from 'react';

import RootLayout from '@/app/_layout';

jest.mock('expo-font', () => ({ ...jest.requireActual('expo-font'), useFonts: jest.fn() }));
jest.mock('expo-splash-screen', () => ({
  preventAutoHideAsync: jest.fn(() => Promise.resolve(true)),
  setOptions: jest.fn(),
  hide: jest.fn(),
}));
// The real provider starts a session read and timers that outlive the test; this test is about
// what the app shows the moment the typeface is ready, so the session stays "still loading".
jest.mock('@/providers/auth-provider', () => {
  // One stable value: a new object per render would re-run the effects that depend on it.
  const value = {
    session: null,
    isLoading: true,
    initializationError: null,
    retryInitialization: () => undefined,
    expireSession: () => undefined,
  };
  return {
    AuthProvider: ({ children }: PropsWithChildren) => children,
    useAuthSession: () => value,
    useViewerId: () => null,
  };
});

jest.mock('expo-linking', () => ({ ...jest.requireActual('expo-linking'), useLinkingURL: jest.fn(() => null) }));

// The layout owns a module-level QueryClient whose cache timers (gcTime, 5 minutes) would keep
// Jest alive after the test; the test keeps a handle on it to clear it.
let mockAppQueryClient: QueryClient | undefined;
jest.mock('@/lib/query/create-query-client', () => {
  const actual = jest.requireActual('@/lib/query/create-query-client');
  return {
    createQueryClient: (...args: Parameters<typeof actual.createQueryClient>) => {
      mockAppQueryClient = actual.createQueryClient(...args);
      return mockAppQueryClient;
    },
  };
});

afterEach(() => mockAppQueryClient?.clear());

describe('Opening the app (spec 0033)', () => {
  it('hands over from the native splash to the branded loading once the typeface is ready', async () => {
    (useFonts as jest.Mock).mockReturnValue([true, null]);
    const tree = await render(<RootLayout />);

    await waitFor(() => expect(SplashScreen.hide).toHaveBeenCalledTimes(1));
    expect(screen.getByRole('progressbar', { name: 'Carregando sua sessão' })).toBeOnTheScreen();
    expect(screen.getByTestId('loading-state-logo', { includeHiddenElements: true })).toBeOnTheScreen();
    tree.unmount();
  });
});
