import { render, screen, waitFor } from '@testing-library/react-native';
import Constants from 'expo-constants';
import { useFonts } from 'expo-font';
import * as SplashScreen from 'expo-splash-screen';

import RootLayout from '@/app/_layout';
import { ProfileHub } from '@/features/profile/components/profile-hub';
import { onRequest } from '@/test-utils/fake-fetch';
import { renderWithProviders } from '@/test-utils/render';

jest.mock('expo-font', () => ({ ...jest.requireActual('expo-font'), useFonts: jest.fn() }));
// Jest has no native manifest: expose the `app.json` version as the build would.
jest.mock('expo-constants', () => ({
  __esModule: true,
  default: { expoConfig: { version: jest.requireActual('../../../app.json').expo.version } },
}));
jest.mock('expo-splash-screen', () => ({
  preventAutoHideAsync: jest.fn(() => Promise.resolve(true)),
  setOptions: jest.fn(),
  hide: jest.fn(),
}));

// Read when the layout module loads, before any test clears the mocks.
const heldAtStartup = (SplashScreen.preventAutoHideAsync as jest.Mock).mock.calls.length;

beforeEach(() => (SplashScreen.hide as jest.Mock).mockClear());

describe('Opening the app (spec 0033)', () => {
  it('holds the native splash from the first frame', () => {
    expect(heldAtStartup).toBe(1);
  });

  it('keeps the splash while the typeface loads', async () => {
    (useFonts as jest.Mock).mockReturnValue([false, null]);
    await render(<RootLayout />);

    expect(screen.getByRole('progressbar', { name: 'Carregando' })).toBeOnTheScreen();
    expect(SplashScreen.hide).not.toHaveBeenCalled();
  });

  it('hands over to the branded loading once the typeface is ready', async () => {
    (useFonts as jest.Mock).mockReturnValue([true, null]);
    await render(<RootLayout />);

    await waitFor(() => expect(SplashScreen.hide).toHaveBeenCalledTimes(1));
  });

  it('never stays on the splash when the typeface fails: the error shows with the brand symbol', async () => {
    (useFonts as jest.Mock).mockReturnValue([false, new Error('font')]);
    await render(<RootLayout />);

    await waitFor(() => expect(SplashScreen.hide).toHaveBeenCalledTimes(1));
    expect(screen.getByRole('alert')).toHaveTextContent('Não foi possível carregar a tipografia do Reelix.');
    expect(screen.getByTestId('root-error-brand', { includeHiddenElements: true })).toBeOnTheScreen();
  });
});

describe('Perfil signature (spec 0033, R12)', () => {
  it('ends the Perfil tab with the logo and the app version, read as one element', async () => {
    const failure = { status: 503, body: { title: 'Indisponível.' } };
    onRequest('GET', '/api/v1/profile', failure);
    onRequest('GET', '/api/v1/gamification/dashboard', failure);
    onRequest('GET', '/api/v1/notifications/inbox/unread-count', failure);
    await renderWithProviders(<ProfileHub />);

    const version = Constants.expoConfig?.version;
    expect(version).toBe('1.0.0');
    expect(screen.getByRole('image', { name: `Reelix, versão ${version}` })).toBeOnTheScreen();
    expect(screen.getByTestId('screen-header-brand', { includeHiddenElements: true })).toBeOnTheScreen();
  });
});
