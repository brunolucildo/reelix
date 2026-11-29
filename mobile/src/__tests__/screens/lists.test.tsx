import { screen, userEvent } from '@testing-library/react-native';

import ListsScreen from '@/app/(tabs)/lists';
import { onRequest, sentRequests } from '@/test-utils/fake-fetch';
import { renderWithProviders } from '@/test-utils/render';
import { setSearchParams } from '@/test-utils/router-mock';

const LIST = '1a2b3c4d-0000-4000-8000-000000000001';
const summary = (overrides: Record<string, unknown> = {}) => ({
  id: LIST,
  name: 'Para o fim de semana',
  description: null,
  createdAt: '2030-06-15T10:00:00+00:00',
  updatedAt: '2030-06-15T10:00:00+00:00',
  totalCount: 0,
  ...overrides,
});
const emptyTitles = { items: [], page: 1, pageSize: 20, totalCount: 0 };

function existingList() {
  onRequest('GET', '/api/v1/lists?page=1&pageSize=20', { body: { items: [summary()], page: 1, pageSize: 20, totalCount: 1 } });
  onRequest('GET', `/api/v1/lists/${LIST}?page=1&pageSize=20`, { body: { list: summary(), titles: emptyTitles } });
}

async function openLists() {
  setSearchParams({ section: 'lists' });
  await renderWithProviders(<ListsScreen />);
}

describe('Minha Lista: listas', () => {
  it('invites to create the first list and creates it', async () => {
    onRequest('GET', '/api/v1/lists?page=1&pageSize=20', { body: { items: [], page: 1, pageSize: 20, totalCount: 0 } });
    onRequest('POST', '/api/v1/lists', { status: 201, body: summary() });
    onRequest('GET', `/api/v1/lists/${LIST}?page=1&pageSize=20`, { body: { list: summary(), titles: emptyTitles } });
    await openLists();
    const user = userEvent.setup();

    expect(await screen.findByText('Nenhuma lista ainda')).toBeOnTheScreen();
    await user.press(screen.getByRole('button', { name: 'Criar lista' }));
    await user.type(screen.getByLabelText('Nome da lista'), 'Para o fim de semana');
    // The empty state and the form both say "Criar lista"; the form's button is the last one.
    await user.press(screen.getAllByRole('button', { name: 'Criar lista' }).at(-1)!);

    expect(await screen.findByText('Lista criada.')).toBeOnTheScreen();
    expect(sentRequests('POST', '/api/v1/lists')[0].body).toEqual({ name: 'Para o fim de semana', description: '' });
  });

  it('edits a list from its options', async () => {
    existingList();
    onRequest('PUT', `/api/v1/lists/${LIST}`, { body: summary({ name: 'Domingo' }) });
    await openLists();
    const user = userEvent.setup();

    await user.press(await screen.findByRole('button', { name: 'Opções da lista Para o fim de semana' }));
    await user.press(screen.getByRole('button', { name: 'Editar lista' }));
    await user.clear(screen.getByLabelText('Nome da lista'));
    await user.type(screen.getByLabelText('Nome da lista'), 'Domingo');
    await user.press(screen.getByRole('button', { name: 'Salvar alterações' }));

    expect(await screen.findByText('Lista atualizada.')).toBeOnTheScreen();
    expect(sentRequests('PUT', `/api/v1/lists/${LIST}`)[0].body).toEqual({ name: 'Domingo', description: '' });
  });

  it('deletes only after confirmation, and cancelling sends nothing', async () => {
    existingList();
    onRequest('DELETE', `/api/v1/lists/${LIST}`, { status: 204 });
    await openLists();
    const user = userEvent.setup();

    await user.press(await screen.findByRole('button', { name: 'Opções da lista Para o fim de semana' }));
    await user.press(screen.getByRole('button', { name: 'Excluir lista' }));
    await user.press(screen.getByRole('button', { name: 'Cancelar' }));
    expect(sentRequests('DELETE')).toHaveLength(0);

    await user.press(screen.getByRole('button', { name: 'Opções da lista Para o fim de semana' }));
    await user.press(screen.getByRole('button', { name: 'Excluir lista' }));
    await user.press(screen.getByRole('button', { name: 'Confirmar exclusão' }));

    expect(await screen.findByText('Lista excluída.')).toBeOnTheScreen();
    expect(sentRequests('DELETE', `/api/v1/lists/${LIST}`)).toHaveLength(1);
  });
});
