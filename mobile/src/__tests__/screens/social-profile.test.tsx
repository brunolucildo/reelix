import { screen, userEvent, waitFor } from '@testing-library/react-native';

import SocialProfileScreen from '@/app/social-profile/[accountId]';
import { failNetwork, onRequest, sentRequests } from '@/test-utils/fake-fetch';
import { mockRouter, setSearchParams } from '@/test-utils/router-mock';
import { renderWithProviders } from '@/test-utils/render';
import { errorToastText } from '@/test-utils/toast';

const ACCOUNT_ID = '0b9f3c1e-6d7a-4f0e-8a51-2f6b8d3c9e47';
const PROFILE_PATH = `/api/v1/social/friends/${ACCOUNT_ID}/profile`;

function profile(overrides: Record<string, unknown> = {}) {
  return {
    accountId: ACCOUNT_ID,
    displayName: 'Carla Souza',
    biography: null,
    avatarKey: null,
    relationshipStatus: null,
    relationshipId: null,
    requestSentByMe: false,
    isSelf: false,
    favoritesShared: false,
    watchHistoryShared: false,
    ratingsShared: false,
    favorites: [],
    ...overrides,
  };
}

beforeEach(() => setSearchParams({ accountId: ACCOUNT_ID }));

describe('Perfil aberto por link', () => {
  it('says the profile is unavailable, without a retry and without a toast, when the API answers 404', async () => {
    onRequest('GET', PROFILE_PATH, { status: 404, body: { title: 'Perfil não encontrado.' } });
    await renderWithProviders(<SocialProfileScreen />);

    expect(await screen.findByText('Perfil indisponível')).toBeOnTheScreen();
    expect(screen.getByText(/Este perfil não está disponível/)).toBeOnTheScreen();
    expect(screen.queryByRole('button', { name: 'Tentar novamente' })).not.toBeOnTheScreen();
    expect(errorToastText()).toBeNull();
  });

  it('gives one way back from the unavailable profile', async () => {
    onRequest('GET', PROFILE_PATH, { status: 404, body: { title: 'Perfil não encontrado.' } });
    await renderWithProviders(<SocialProfileScreen />);

    await userEvent.setup().press(await screen.findByRole('button', { name: 'Ir para o Social' }));

    expect(mockRouter.replace).toHaveBeenCalledWith('/social');
  });

  it('keeps the retry for a network failure', async () => {
    failNetwork();
    await renderWithProviders(<SocialProfileScreen />);

    expect(await screen.findByText('Não foi possível carregar este perfil.')).toBeOnTheScreen();
    expect(screen.getByRole('button', { name: 'Tentar novamente' })).toBeOnTheScreen();
  });

  it('opens the own profile tab when the link points to the signed in person', async () => {
    onRequest('GET', PROFILE_PATH, { body: profile({ isSelf: true }) });
    await renderWithProviders(<SocialProfileScreen />);

    await waitFor(() => expect(mockRouter.replace).toHaveBeenCalledWith('/profile'));
    expect(sentRequests('GET').map((request) => request.url.pathname)).toEqual([PROFILE_PATH]);
  });

  it('shows a visible profile with the person name', async () => {
    onRequest('GET', PROFILE_PATH, { body: profile() });
    onRequest('GET', `/api/v1/gamification/users/${ACCOUNT_ID}/badges`, { body: { badges: [] } });
    await renderWithProviders(<SocialProfileScreen />);

    expect(await screen.findByText('Carla Souza')).toBeOnTheScreen();
  });
});
