import { act, waitFor } from '@testing-library/react-native';

import { useListMutations } from '@/features/lists/hooks/use-list-mutations';
import { listsQueryKeys } from '@/features/lists/query-keys';
import { onRequest, sentRequests } from '@/test-utils/fake-fetch';
import { errorToastText } from '@/test-utils/toast';
import { renderHookWithProviders } from '@/test-utils/render';

const LIST = '1a2b3c4d-0000-4000-8000-000000000001';
const summary = {
  id: LIST,
  name: 'Para o fim de semana',
  description: null,
  createdAt: '2030-06-15T10:00:00+00:00',
  updatedAt: '2030-06-15T10:00:00+00:00',
  totalCount: 0,
};

describe('useListMutations', () => {
  it('creates a list, refreshes the lists caches and says so', async () => {
    onRequest('POST', '/api/v1/lists', { status: 201, body: summary });
    const { result, queryClient } = await renderHookWithProviders(() => useListMutations());
    const invalidate = jest.spyOn(queryClient, 'invalidateQueries');

    let saved: unknown;
    await act(async () => {
      saved = await result.current.saveList(null, 'Para o fim de semana', '');
    });

    expect(saved).toEqual(summary);
    expect(sentRequests('POST', '/api/v1/lists')[0].body).toEqual({ name: 'Para o fim de semana', description: '' });
    expect(invalidate).toHaveBeenCalledWith({ queryKey: listsQueryKeys.customAll });
    expect(result.current.successMessage).toBe('Lista criada.');
  });

  it('updates an existing list with PUT', async () => {
    onRequest('PUT', `/api/v1/lists/${LIST}`, { body: { ...summary, name: 'Domingo' } });
    const { result } = await renderHookWithProviders(() => useListMutations());

    await act(async () => {
      await result.current.saveList(summary, 'Domingo', 'Filmes curtos');
    });

    expect(sentRequests('PUT', `/api/v1/lists/${LIST}`)[0].body).toEqual({ name: 'Domingo', description: 'Filmes curtos' });
    expect(result.current.successMessage).toBe('Lista atualizada.');
  });

  it('deletes a list once', async () => {
    onRequest('DELETE', `/api/v1/lists/${LIST}`, { status: 204 });
    const { result } = await renderHookWithProviders(() => useListMutations());

    await act(async () => {
      await result.current.deleteList(LIST);
    });

    expect(sentRequests('DELETE')).toHaveLength(1);
    expect(result.current.successMessage).toBe('Lista excluída.');
  });

  it('shows the API message in a toast and resolves to null when saving fails', async () => {
    onRequest('POST', '/api/v1/lists', { status: 409, body: { title: 'Conflito', detail: 'Já existe uma lista com esse nome.' } });
    const { result } = await renderHookWithProviders(() => useListMutations());

    let saved: unknown = 'not-called';
    await act(async () => {
      saved = await result.current.saveList(null, 'Duplicada', '');
    });

    expect(saved).toBeNull();
    await waitFor(() => expect(errorToastText()).toMatch(/Já existe uma lista com esse nome/));
    expect(result.current.successMessage).toBeNull();
  });
});
