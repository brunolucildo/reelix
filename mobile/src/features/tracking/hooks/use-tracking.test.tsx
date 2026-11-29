import { act, waitFor } from '@testing-library/react-native';

import { trackingQueryKeys, useMovieWatchedToggle, useTrackingHistory } from '@/features/tracking/hooks/use-tracking';
import { onRequest, sentRequests } from '@/test-utils/fake-fetch';
import { errorToastText } from '@/test-utils/toast';
import { renderHookWithProviders } from '@/test-utils/render';

const TITLE = '7f3c2b1a-0000-4000-8000-000000000001';
// React Query re-renders only for the fields read during render (tracked queries), so the hooks
// below read what the test asserts, as a screen would.
const useToggleView = () => {
  const { status, isWatched, isBusy, toggle } = useMovieWatchedToggle(TITLE);
  return { loaded: status.isSuccess, isWatched, isBusy, toggle };
};
const useHistoryView = () => {
  const { data, isError } = useTrackingHistory();
  return { items: data?.items, isError };
};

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

describe('useMovieWatchedToggle', () => {
  it('marks an unwatched movie, then reads it as watched and refreshes tracking', async () => {
    onRequest('GET', `/api/v1/tracking/movies/${TITLE}`, { body: false });
    onRequest('PUT', `/api/v1/tracking/movies/${TITLE}`, { body: entry });
    const { result, queryClient } = await renderHookWithProviders(useToggleView);
    await waitFor(() => expect(result.current.loaded).toBe(true));
    const invalidate = jest.spyOn(queryClient, 'invalidateQueries');

    await act(async () => result.current.toggle());

    await waitFor(() => expect(result.current.isWatched).toBe(true));
    expect(sentRequests('PUT', `/api/v1/tracking/movies/${TITLE}`)[0].body).toEqual({ watchedAt: null });
    expect(invalidate).toHaveBeenCalledWith({ queryKey: trackingQueryKeys.all });
  });

  it('unmarks a watched movie with DELETE', async () => {
    onRequest('GET', `/api/v1/tracking/movies/${TITLE}`, { body: true });
    onRequest('DELETE', `/api/v1/tracking/movies/${TITLE}`, { status: 204 });
    const { result } = await renderHookWithProviders(useToggleView);
    await waitFor(() => expect(result.current.isWatched).toBe(true));

    await act(async () => result.current.toggle());

    await waitFor(() => expect(result.current.isWatched).toBe(false));
    expect(sentRequests('DELETE')).toHaveLength(1);
  });

  it('keeps the status and shows a toast when saving fails', async () => {
    onRequest('GET', `/api/v1/tracking/movies/${TITLE}`, { body: false });
    onRequest('PUT', `/api/v1/tracking/movies/${TITLE}`, { status: 500, body: { title: 'Erro interno' } });
    const { result } = await renderHookWithProviders(useToggleView);
    await waitFor(() => expect(result.current.loaded).toBe(true));

    await act(async () => result.current.toggle());

    await waitFor(() => expect(errorToastText()).toMatch(/Não foi possível salvar seu acompanhamento/));
    expect(result.current.isWatched).toBe(false);
  });
});

describe('useTrackingHistory', () => {
  it('reads a page of history', async () => {
    onRequest('GET', '/api/v1/tracking/history?page=1&pageSize=20&sort=newest', {
      body: { items: [entry], page: 1, pageSize: 20, totalCount: 1 },
    });

    const { result } = await renderHookWithProviders(useHistoryView);

    await waitFor(() => expect(result.current.items).toHaveLength(1));
  });

  it('turns a failed load into a toast, not inline text', async () => {
    onRequest('GET', '/api/v1/tracking/history?page=1&pageSize=20&sort=newest', { status: 503 });

    const { result } = await renderHookWithProviders(useHistoryView);

    await waitFor(() => expect(result.current.isError).toBe(true));
    expect(errorToastText()).toMatch(/Não foi possível carregar seu histórico/);
  });
});
