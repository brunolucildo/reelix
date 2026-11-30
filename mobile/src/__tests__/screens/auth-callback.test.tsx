import { screen, userEvent, waitFor } from '@testing-library/react-native';
import * as Linking from 'expo-linking';

import AuthCallbackScreen from '@/app/auth/callback';
import { mockRouter, setSearchParams } from '@/test-utils/router-mock';
import { renderWithProviders } from '@/test-utils/render';
import { supabase } from '@/test-utils/supabase-mock';

jest.mock('expo-linking', () => ({ ...jest.requireActual('expo-linking'), useLinkingURL: jest.fn(() => null) }));

const useLinkingURL = Linking.useLinkingURL as jest.Mock;
const INVALID_LINK = /Este link de autenticação é inválido ou expirou/;

function openLink(url: string | null, params: Record<string, string> = {}) {
  useLinkingURL.mockReturnValue(url);
  setSearchParams(params);
  return renderWithProviders(<AuthCallbackScreen />, { signedIn: false });
}

describe('Callback dos e-mails de autenticação', () => {
  it('confirms the sign up with the code of the link and opens the app', async () => {
    await openLink('reelix://auth/callback?code=abc123&flow=signup');

    await waitFor(() => expect(supabase.auth.exchangeCodeForSession).toHaveBeenCalledWith('abc123'));
    await waitFor(() => expect(mockRouter.replace).toHaveBeenCalledWith('/'));
  });

  it('sends the recovery link to the new password screen', async () => {
    await openLink('reelix://auth/callback?code=xyz&flow=recovery&type=recovery');

    await waitFor(() => expect(supabase.auth.exchangeCodeForSession).toHaveBeenCalledWith('xyz'));
    await waitFor(() => expect(mockRouter.replace).toHaveBeenCalledWith('/auth/reset-password'));
  });

  it('verifies a link that carries a token hash', async () => {
    await openLink('reelix://auth/callback?token_hash=hash1&type=signup&flow=signup');

    await waitFor(() =>
      expect(supabase.auth.verifyOtp).toHaveBeenCalledWith({ token_hash: 'hash1', type: 'signup' }),
    );
  });

  it('starts the session from tokens in the fragment', async () => {
    await openLink('reelix://auth/callback#access_token=a1&refresh_token=r1&type=recovery');

    await waitFor(() =>
      expect(supabase.auth.setSession).toHaveBeenCalledWith({ access_token: 'a1', refresh_token: 'r1' }),
    );
  });

  it('asks for a new link when the code cannot be exchanged (expired, used or opened on another device)', async () => {
    supabase.auth.exchangeCodeForSession.mockResolvedValueOnce({ data: { session: null, user: null }, error: new Error('invalid') } as never);

    await openLink('reelix://auth/callback?code=old&flow=recovery');

    expect(await screen.findByText(INVALID_LINK, { exact: false })).toBeOnTheScreen();
    expect(screen.getByRole('link', { name: 'Voltar para entrar' })).toBeOnTheScreen();
    await userEvent.setup().press(screen.getByRole('link', { name: 'Pedir novo link' }));
    expect(mockRouter.push).toHaveBeenCalledWith('/forgot-password');
  });

  it.each([
    ['reelix://auth/callback?error=access_denied&error_code=otp_expired&flow=signup', {}, '/sign-up'],
    ['reelix://auth/callback#error=access_denied&error_code=otp_expired', { flow: 'recovery' }, '/forgot-password'],
  ])('shows the invalid link message for %s', async (url, params, href) => {
    await openLink(url, params);

    expect(await screen.findByText(INVALID_LINK, { exact: false })).toBeOnTheScreen();
    expect(supabase.auth.exchangeCodeForSession).not.toHaveBeenCalled();
    await userEvent.setup().press(screen.getByRole('link', { name: 'Pedir novo link' }));
    expect(mockRouter.push).toHaveBeenCalledWith(href);
  });

  it('rejects a link without any credential and offers only the way back when the flow is unknown', async () => {
    await openLink('reelix://auth/callback');

    expect(await screen.findByText(INVALID_LINK, { exact: false })).toBeOnTheScreen();
    expect(screen.queryByRole('link', { name: 'Pedir novo link' })).not.toBeOnTheScreen();
    expect(screen.getByRole('link', { name: 'Voltar para entrar' })).toBeOnTheScreen();
  });

  it('does not crash on a malformed link', async () => {
    await openLink('::::not a url', {});

    expect(await screen.findByText(INVALID_LINK, { exact: false })).toBeOnTheScreen();
  });
});
