import { screen, userEvent, waitFor } from '@testing-library/react-native';

import SignInScreen from '@/app/index';
import SignUpScreen from '@/app/sign-up';
import { renderWithProviders } from '@/test-utils/render';
import { supabase } from '@/test-utils/supabase-mock';
import { errorToastText } from '@/test-utils/toast';

describe('Entrar', () => {
  it('validates the fields inline and does not call the API', async () => {
    await renderWithProviders(<SignInScreen />, { signedIn: false });

    await userEvent.setup().press(screen.getByRole('button', { name: 'Entrar' }));

    expect(await screen.findByText('Informe um e-mail válido.')).toBeOnTheScreen();
    expect(screen.getByText('Informe sua senha.')).toBeOnTheScreen();
    expect(supabase.auth.signInWithPassword).not.toHaveBeenCalled();
    expect(errorToastText()).toBeNull();
  });

  it('signs in with the trimmed e-mail', async () => {
    await renderWithProviders(<SignInScreen />, { signedIn: false });
    const user = userEvent.setup();

    await user.type(screen.getByLabelText('E-mail'), ' ana@example.com ');
    await user.type(screen.getByLabelText('Senha'), 'segredo-de-teste');
    await user.press(screen.getByRole('button', { name: 'Entrar' }));

    await waitFor(() =>
      expect(supabase.auth.signInWithPassword).toHaveBeenCalledWith({ email: 'ana@example.com', password: 'segredo-de-teste' }),
    );
  });

  it('shows a rejected sign-in in a toast, not inline', async () => {
    supabase.auth.signInWithPassword.mockResolvedValueOnce({
      data: { session: null, user: null },
      error: Object.assign(new Error('Invalid login credentials'), { code: 'invalid_credentials', status: 400 }),
    } as never);
    await renderWithProviders(<SignInScreen />, { signedIn: false });
    const user = userEvent.setup();

    await user.type(screen.getByLabelText('E-mail'), 'ana@example.com');
    await user.type(screen.getByLabelText('Senha'), 'errada');
    await user.press(screen.getByRole('button', { name: 'Entrar' }));

    await waitFor(() => expect(errorToastText()).toMatch(/E-mail ou senha inválidos/));
    expect(screen.queryByText('Informe sua senha.')).not.toBeOnTheScreen();
  });
});

describe('Criar conta', () => {
  it('asks for 8 characters inline', async () => {
    await renderWithProviders(<SignUpScreen />, { signedIn: false });
    const user = userEvent.setup();

    await user.type(screen.getByLabelText('E-mail'), 'ana@example.com');
    await user.type(screen.getByLabelText(/Senha/), '1234567');
    await user.press(screen.getByRole('button', { name: 'Criar conta' }));

    expect(await screen.findByText('A senha deve ter pelo menos 8 caracteres.')).toBeOnTheScreen();
    expect(supabase.auth.signUp).not.toHaveBeenCalled();
  });

  it('explains a weak password from the server in a toast', async () => {
    supabase.auth.signUp.mockResolvedValueOnce({
      data: { session: null, user: null },
      error: Object.assign(new Error('Weak password'), { code: 'weak_password', status: 422 }),
    } as never);
    await renderWithProviders(<SignUpScreen />, { signedIn: false });
    const user = userEvent.setup();

    await user.type(screen.getByLabelText('E-mail'), 'ana@example.com');
    await user.type(screen.getByLabelText(/Senha/), '12345678');
    await user.press(screen.getByRole('button', { name: 'Criar conta' }));

    await waitFor(() => expect(errorToastText()).toMatch(/não atende aos requisitos de segurança/));
    expect(supabase.auth.signUp).toHaveBeenCalledWith({
      email: 'ana@example.com',
      password: '12345678',
      options: { emailRedirectTo: 'reelix://auth/callback?flow=signup' },
    });
  });
});
