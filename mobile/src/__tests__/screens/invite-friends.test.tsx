import { screen, userEvent, waitFor } from '@testing-library/react-native';

import { InviteFriends } from '@/features/social/components/invite-friends';
import { shareInvite } from '@/services/share-invite';
import { onRequest } from '@/test-utils/fake-fetch';
import { mockRouter } from '@/test-utils/router-mock';
import { renderWithProviders } from '@/test-utils/render';
import { errorToastText } from '@/test-utils/toast';

jest.mock('@/services/share-invite', () => ({ shareInvite: jest.fn(() => Promise.resolve('shared')) }));

const ACCOUNT_ID = '0b9f3c1e-6d7a-4f0e-8a51-2f6b8d3c9e47';
const share = shareInvite as jest.Mock;

function profile(overrides: Record<string, unknown> = {}) {
  return {
    displayName: 'Ana',
    biography: null,
    avatarUrl: null,
    avatarKey: null,
    profileIsPublic: false,
    favoritesArePublic: false,
    watchHistoryIsPublic: false,
    isDiscoverable: true,
    watchHistorySharedWithFriends: false,
    favoritesSharedWithFriends: false,
    ratingsSharedWithFriends: false,
    ...overrides,
  };
}

function givenAccountAndProfile(profileOverrides: Record<string, unknown> = {}) {
  onRequest('GET', '/api/v1/auth/me', {
    body: { id: ACCOUNT_ID, email: 'ana@example.com', createdAt: '2030-01-10T12:00:00+00:00', deletionScheduledFor: null },
  });
  onRequest('GET', '/api/v1/profile', { body: profile(profileOverrides) });
}

async function pressInvite() {
  const user = userEvent.setup();
  const button = await screen.findByRole('button', { name: 'Convidar amigos' });
  await waitFor(() => expect(button).toBeEnabled());
  await user.press(button);
  return user;
}

beforeEach(() => share.mockClear());

describe('Convidar amigos', () => {
  it('shares a link that only holds the account id, with how to open it', async () => {
    givenAccountAndProfile();
    await renderWithProviders(<InviteFriends />);

    await pressInvite();

    await waitFor(() => expect(share).toHaveBeenCalledTimes(1));
    const [message] = share.mock.calls[0] as [string];
    expect(message).toContain(`reelix://social-profile/${ACCOUNT_ID}`);
    expect(message).toContain('copie e cole no navegador do celular com o Reelix instalado');
    expect(message).not.toContain('ana@example.com');
    expect(message).not.toContain('Ana');
  });

  it('works when the profile is public even if it is not discoverable', async () => {
    givenAccountAndProfile({ profileIsPublic: true, isDiscoverable: false });
    await renderWithProviders(<InviteFriends />);

    await pressInvite();

    await waitFor(() => expect(share).toHaveBeenCalledTimes(1));
  });

  it('warns before sharing when the profile is private and not discoverable, and leads to the profile settings', async () => {
    givenAccountAndProfile({ profileIsPublic: false, isDiscoverable: false });
    await renderWithProviders(<InviteFriends />);

    const user = await pressInvite();

    expect(await screen.findByText('Seu perfil está privado')).toBeOnTheScreen();
    expect(share).not.toHaveBeenCalled();
    await user.press(screen.getByRole('button', { name: 'Editar perfil' }));
    expect(mockRouter.push).toHaveBeenCalledWith('/edit-profile');
  });

  it('tells the person when the invite was only copied', async () => {
    share.mockResolvedValueOnce('copied');
    givenAccountAndProfile();
    await renderWithProviders(<InviteFriends />);

    await pressInvite();

    expect(await screen.findByText('Convite copiado. Cole em uma conversa.')).toBeOnTheScreen();
  });

  it('says so when the invite could not be shared', async () => {
    share.mockRejectedValueOnce(new Error('share failed'));
    givenAccountAndProfile();
    await renderWithProviders(<InviteFriends />);

    await pressInvite();

    await waitFor(() => expect(errorToastText()).toContain('Não foi possível compartilhar o convite.'));
  });

  it('stays quiet when the person closes the share sheet', async () => {
    share.mockResolvedValueOnce('dismissed');
    givenAccountAndProfile();
    await renderWithProviders(<InviteFriends />);

    await pressInvite();

    await waitFor(() => expect(share).toHaveBeenCalledTimes(1));
    expect(errorToastText()).toBeNull();
  });
});
