import { act, screen, userEvent } from '@testing-library/react-native';
import { useEffect } from 'react';

import { useToast } from '@/providers/toast-provider';
import { renderWithProviders } from '@/test-utils/render';
import { errorToastText, queryErrorToast } from '@/test-utils/toast';

function ShowsError({ message }: { message: string }) {
  const { showError } = useToast();
  useEffect(() => showError(message), [message, showError]);
  return null;
}

function ShowsSuccess() {
  const { showToast } = useToast();
  useEffect(() => showToast('Perfil salvo.', 'success'), [showToast]);
  return null;
}

describe('ToastProvider', () => {
  afterEach(() => jest.useRealTimers());

  it('announces an error as an alert with its message', async () => {
    await renderWithProviders(<ShowsError message="Não foi possível carregar seu histórico. Tente novamente." />);

    expect(queryErrorToast()).not.toBeNull();
    expect(errorToastText()).toMatch(/Algo deu errado.*Não foi possível carregar seu histórico/);
  });

  it('shows success politely, without the alert role', async () => {
    await renderWithProviders(<ShowsSuccess />);

    expect(screen.getByText('Tudo certo')).toBeOnTheScreen();
    expect(queryErrorToast()).toBeNull();
  });

  it('disappears after 5 seconds', async () => {
    jest.useFakeTimers();
    await renderWithProviders(<ShowsError message="Falhou." />);

    await act(async () => jest.advanceTimersByTime(4999));
    expect(queryErrorToast()).not.toBeNull();
    await act(async () => jest.advanceTimersByTime(1));
    expect(queryErrorToast()).toBeNull();
  });

  it('closes on "Fechar aviso"', async () => {
    await renderWithProviders(<ShowsError message="Falhou." />);

    await userEvent.setup().press(screen.getByRole('button', { name: 'Fechar aviso' }));

    expect(queryErrorToast()).toBeNull();
  });
});
