import { screen, userEvent } from '@testing-library/react-native';

import { MovieWatchedAction } from '@/features/tracking/components/movie-watched-action';
import { onRequest, sentRequests } from '@/test-utils/fake-fetch';
import { renderWithProviders } from '@/test-utils/render';
import { errorToastText } from '@/test-utils/toast';

const TITLE = '7f3c2b1a-0000-4000-8000-000000000001';
const path = `/api/v1/tracking/movies/${TITLE}`;
const entry = {
  id: '7f3c2b1a-0000-4000-8000-0000000000aa',
  type: 'movie',
  targetId: TITLE,
  seriesId: null,
  watchedAt: '2030-06-15T10:00:00+00:00',
  provider: 'tmdb',
  externalId: '693134',
  seriesExternalId: null,
};

describe('marcar um filme como assistido', () => {
  it('marks and then unmarks the movie from the same button', async () => {
    onRequest('GET', path, { body: false });
    onRequest('PUT', path, { body: entry });
    onRequest('DELETE', path, { status: 204 });
    await renderWithProviders(<MovieWatchedAction titleId={TITLE} title="Duna: Parte Dois" />);
    const user = userEvent.setup();

    await user.press(await screen.findByRole('button', { name: 'Marcar Duna: Parte Dois como assistido', busy: false, disabled: false }));
    const watched = await screen.findByRole('button', { name: 'Duna: Parte Dois está marcado como assistido. Desmarcar', busy: false, disabled: false });
    expect(sentRequests('PUT', path)).toHaveLength(1);

    await user.press(watched);
    expect(await screen.findByRole('button', { name: 'Marcar Duna: Parte Dois como assistido', busy: false, disabled: false })).toBeOnTheScreen();
    expect(sentRequests('DELETE', path)).toHaveLength(1);
  });

  it('keeps the movie unwatched and explains the failure in a toast', async () => {
    onRequest('GET', path, { body: false });
    onRequest('PUT', path, { status: 503 });
    await renderWithProviders(<MovieWatchedAction titleId={TITLE} title="Duna: Parte Dois" />);

    await userEvent.setup().press(await screen.findByRole('button', { name: 'Marcar Duna: Parte Dois como assistido', busy: false, disabled: false }));

    await screen.findByText(/Não foi possível salvar seu acompanhamento/);
    expect(errorToastText()).toMatch(/Algo deu errado/);
    expect(screen.getByRole('button', { name: 'Marcar Duna: Parte Dois como assistido' })).toBeOnTheScreen();
  });

  it('offers to retry when the status cannot be read', async () => {
    onRequest('GET', path, { status: 500 });
    onRequest('GET', path, { body: true });
    await renderWithProviders(<MovieWatchedAction titleId={TITLE} title="Duna: Parte Dois" />);

    await userEvent.setup().press(await screen.findByRole('button', { name: 'Tentar carregar se você já viu' }));

    expect(await screen.findByRole('button', { name: 'Duna: Parte Dois está marcado como assistido. Desmarcar', busy: false, disabled: false })).toBeOnTheScreen();
  });
});
