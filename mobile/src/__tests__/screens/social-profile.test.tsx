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

const OTHER_ACCOUNT_ID = '9a2d7e44-1b3c-4c58-9d6f-5e0a7c1b2d33';

function signedInAs(id: string) {
  onRequest('GET', '/api/v1/auth/me', {
    body: { id, email: 'ana@example.com', createdAt: '2030-01-10T12:00:00+00:00', deletionScheduledFor: null },
  });
}

beforeEach(() => setSearchParams({ accountId: ACCOUNT_ID }));

function renderScreen(signedInAccountId = OTHER_ACCOUNT_ID) {
  signedInAs(signedInAccountId);
  return renderWithProviders(<SocialProfileScreen />);
}

describe('Perfil aberto por link', () => {
  it('says the profile is unavailable, without a retry and without a toast, when the API answers 404', async () => {
    onRequest('GET', PROFILE_PATH, { status: 404, body: { title: 'Perfil não encontrado.' } });
    await renderScreen();

    expect(await screen.findByText('Perfil indisponível')).toBeOnTheScreen();
    expect(screen.getByText(/Este perfil não está disponível/)).toBeOnTheScreen();
    expect(screen.queryByRole('button', { name: 'Tentar novamente' })).not.toBeOnTheScreen();
    expect(errorToastText()).toBeNull();
  });

  it('gives one way back from the unavailable profile', async () => {
    onRequest('GET', PROFILE_PATH, { status: 404, body: { title: 'Perfil não encontrado.' } });
    await renderScreen();

    await userEvent.setup().press(await screen.findByRole('button', { name: 'Ir para o Social' }));

    expect(mockRouter.replace).toHaveBeenCalledWith('/social');
  });

  it('keeps the retry for a network failure', async () => {
    failNetwork();
    await renderScreen();

    expect(await screen.findByText('Não foi possível carregar este perfil.')).toBeOnTheScreen();
    expect(screen.getByRole('button', { name: 'Tentar novamente' })).toBeOnTheScreen();
  });

  it('opens the own profile tab when the link points to the signed in person', async () => {
    onRequest('GET', PROFILE_PATH, { body: profile({ isSelf: true }) });
    await renderScreen();

    await waitFor(() => expect(mockRouter.replace).toHaveBeenCalledWith('/profile'));
    expect(sentRequests('GET').map((request) => request.url.pathname)).toEqual(expect.arrayContaining([PROFILE_PATH]));
    expect(sentRequests('GET', `/api/v1/gamification/users/${ACCOUNT_ID}/badges`)).toHaveLength(0);
  });

  it('opens the own profile tab even when the account has no profile row yet (the API answers 404)', async () => {
    onRequest('GET', PROFILE_PATH, { status: 404, body: { title: 'Perfil não encontrado.' } });
    await renderScreen(ACCOUNT_ID);

    await waitFor(() => expect(mockRouter.replace).toHaveBeenCalledWith('/profile'));
    expect(screen.queryByText('Perfil indisponível')).not.toBeOnTheScreen();
  });

  it('offers to report and to block the person on the profile of someone else', async () => {
    onRequest('GET', PROFILE_PATH, { body: profile() });
    onRequest('GET', `/api/v1/gamification/users/${ACCOUNT_ID}/badges`, { body: { badges: [] } });
    onRequest('POST', '/api/v1/reports', { status: 201, body: { id: ACCOUNT_ID, ownerAccountId: ACCOUNT_ID } });
    onRequest('PUT', `/api/v1/blocks/${ACCOUNT_ID}`, { status: 204 });
    await renderScreen();
    const user = userEvent.setup();

    await user.press(await screen.findByRole('button', { name: 'Denunciar perfil' }));
    await user.press(screen.getByRole('radio', { name: 'Conteúdo impróprio' }));
    await user.press(screen.getByRole('button', { name: 'Enviar denúncia' }));

    await waitFor(() => expect(sentRequests('POST', '/api/v1/reports')).toHaveLength(1));
    expect(sentRequests('POST', '/api/v1/reports')[0].body).toMatchObject({
      targetType: 'profile',
      targetId: ACCOUNT_ID,
      reason: 'inappropriate',
    });
    await user.press(await screen.findByRole('button', { name: 'Bloquear Carla Souza também' }));
    await waitFor(() => expect(sentRequests('PUT', `/api/v1/blocks/${ACCOUNT_ID}`)).toHaveLength(1));
  });

  it('shows a visible profile with the person name', async () => {
    onRequest('GET', PROFILE_PATH, { body: profile() });
    onRequest('GET', `/api/v1/gamification/users/${ACCOUNT_ID}/badges`, { body: { badges: [] } });
    await renderScreen();

    expect(await screen.findByText('Carla Souza')).toBeOnTheScreen();
  });
});
