import { screen, userEvent, waitFor } from '@testing-library/react-native';

import AccountScreen from '@/app/account';
import { PendingDeletionScreen } from '@/features/account/components/pending-deletion-screen';
import { shareJsonFile } from '@/services/share-json-file';
import { onRequest, sentRequests } from '@/test-utils/fake-fetch';
import { renderWithProviders } from '@/test-utils/render';
import { signInTestUser, supabase } from '@/test-utils/supabase-mock';
import { errorToastText } from '@/test-utils/toast';

jest.mock('@/services/share-json-file', () => ({ shareJsonFile: jest.fn(() => Promise.resolve()) }));

const SCHEDULED_FOR = '2030-06-29T10:20:30+00:00';

beforeEach(() => (shareJsonFile as jest.Mock).mockClear());

describe('Conta e dados', () => {
  it('exports the data from the API and hands the JSON file to the system', async () => {
    onRequest('GET', '/api/v1/account/export', { body: { exportedAt: '2030-06-15T10:20:30+00:00', account: { id: 'a' }, users: { profile: null } } });
    await renderWithProviders(<AccountScreen />);

    await userEvent.setup().press(screen.getByRole('button', { name: 'Exportar meus dados' }));

    expect(await screen.findByText('Seus dados foram exportados.')).toBeOnTheScreen();
    expect(shareJsonFile).toHaveBeenCalledTimes(1);
    const [fileName, text] = (shareJsonFile as jest.Mock).mock.calls[0] as [string, string];
    expect(fileName).toMatch(/^reelix-meus-dados-\d{4}-\d{2}-\d{2}\.json$/);
    expect(JSON.parse(text)).toMatchObject({ users: { profile: null } });
  });

  it('says so when the hourly limit of exports is reached', async () => {
    onRequest('GET', '/api/v1/account/export', {
      status: 429,
      body: { title: 'Limite de solicitações excedido.', detail: 'Você exportou várias vezes. Tente de novo em uma hora.' },
    });
    await renderWithProviders(<AccountScreen />);

    await userEvent.setup().press(screen.getByRole('button', { name: 'Exportar meus dados' }));

    await waitFor(() => expect(errorToastText()).toContain('Você exportou várias vezes. Tente de novo em uma hora.'));
    expect(shareJsonFile).not.toHaveBeenCalled();
  });
});

describe('Excluir minha conta', () => {
  async function openDialog() {
    await renderWithProviders(<AccountScreen />);
    const user = userEvent.setup();
    await user.press(screen.getAllByRole('button', { name: 'Excluir minha conta' })[0]);
    return user;
  }

  it('explains the 14 days and the anonymization before asking for the password', async () => {
    await openDialog();

    expect(await screen.findByText(/Sua conta fica desativada por 14 dias e depois é apagada de vez/)).toBeOnTheScreen();
    expect(screen.getByText(/Usuário Reelix/)).toBeOnTheScreen();
    expect(screen.getByLabelText('Sua senha')).toBeOnTheScreen();
  });

  it('asks for the password inline and calls nothing without it', async () => {
    const user = await openDialog();

    await user.press(screen.getAllByRole('button', { name: 'Excluir minha conta' }).at(-1)!);

    expect(await screen.findByText('Informe sua senha.')).toBeOnTheScreen();
    expect(supabase.auth.signInWithPassword).not.toHaveBeenCalled();
    expect(sentRequests('POST', '/api/v1/account/deletion')).toHaveLength(0);
  });

  it('a wrong password is an inline message and schedules nothing', async () => {
    supabase.auth.signInWithPassword.mockResolvedValueOnce({
      data: { session: null, user: null },
      error: Object.assign(new Error('Invalid login credentials'), { code: 'invalid_credentials', status: 400 }),
    } as never);
    const user = await openDialog();

    await user.type(await screen.findByLabelText('Sua senha'), 'errada');
    await user.press(screen.getAllByRole('button', { name: 'Excluir minha conta' }).at(-1)!);

    expect(await screen.findByText('Senha incorreta.')).toBeOnTheScreen();
    expect(supabase.auth.signInWithPassword).toHaveBeenCalledWith({ email: 'ana@example.com', password: 'errada' });
    expect(sentRequests('POST', '/api/v1/account/deletion')).toHaveLength(0);
    expect(errorToastText()).toBeNull();
  });

  it('with the right password signs in again and then schedules the deletion', async () => {
    onRequest('POST', '/api/v1/account/deletion', { status: 202, body: { scheduledFor: SCHEDULED_FOR } });
    const user = await openDialog();

    await user.type(await screen.findByLabelText('Sua senha'), 'segredo-de-teste');
    await user.press(screen.getAllByRole('button', { name: 'Excluir minha conta' }).at(-1)!);

    await waitFor(() => expect(sentRequests('POST', '/api/v1/account/deletion')).toHaveLength(1));
    expect(supabase.auth.signInWithPassword).toHaveBeenCalledWith({ email: 'ana@example.com', password: 'segredo-de-teste' });
    expect(supabase.auth.signInWithPassword).toHaveBeenCalledTimes(1);
  });

  it('a 401 that asks for a recent sign-in is a toast and does not end the session', async () => {
    onRequest('POST', '/api/v1/account/deletion', {
      status: 401,
      body: { title: 'Confirme sua senha', detail: 'Confirme sua senha de novo para continuar.', code: 'recent_login_required' },
    });
    const user = await openDialog();

    await user.type(await screen.findByLabelText('Sua senha'), 'segredo-de-teste');
    await user.press(screen.getAllByRole('button', { name: 'Excluir minha conta' }).at(-1)!);

    // The dialog and the screen each draw a toast viewport, so the message can appear twice.
    await waitFor(() => expect(screen.getAllByText('Confirme sua senha de novo para continuar.').length).toBeGreaterThan(0));
    expect(supabase.auth.signOut).not.toHaveBeenCalled();
  });
});

describe('Conta em exclusão', () => {
  it('shows the date and lets the user cancel the deletion', async () => {
    signInTestUser();
    onRequest('POST', '/api/v1/account/deletion/cancel', { status: 204 });
    await renderWithProviders(<PendingDeletionScreen scheduledFor={SCHEDULED_FOR} />);

    expect(screen.getByRole('header', { name: /Sua conta será excluída em 29 de junho de 2030/ })).toBeOnTheScreen();
    await userEvent.setup().press(screen.getByRole('button', { name: 'Cancelar exclusão' }));

    expect(await screen.findByText('Exclusão cancelada. Sua conta voltou ao normal.')).toBeOnTheScreen();
    expect(sentRequests('POST', '/api/v1/account/deletion/cancel')).toHaveLength(1);
  });

  it('can still export the data and sign out, and offers nothing else', async () => {
    signInTestUser();
    onRequest('GET', '/api/v1/account/export', { body: { exportedAt: '2030-06-15T10:20:30+00:00' } });
    await renderWithProviders(<PendingDeletionScreen scheduledFor={SCHEDULED_FOR} />);
    const user = userEvent.setup();

    await user.press(screen.getByRole('button', { name: 'Exportar meus dados' }));
    await waitFor(() => expect(shareJsonFile).toHaveBeenCalled());
    await user.press(screen.getByRole('button', { name: 'Sair' }));

    await waitFor(() => expect(supabase.auth.signOut).toHaveBeenCalledWith({ scope: 'local' }));
    expect(screen.queryByRole('tab')).not.toBeOnTheScreen();
  });
});
