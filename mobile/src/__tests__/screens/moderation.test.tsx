import { screen, userEvent, waitFor } from '@testing-library/react-native';

import BlockedPeopleScreen from '@/app/blocked-people';
import { BlockPersonDialog } from '@/features/moderation/components/block-person-dialog';
import { ReportDialog } from '@/features/moderation/components/report-dialog';
import { CommentCard } from '@/features/ratings/components/comment-card';
import type { CommentItem } from '@/features/ratings/api/ratings-api';
import { failNetwork, onRequest, sentRequests } from '@/test-utils/fake-fetch';
import { renderWithProviders } from '@/test-utils/render';

const COMMENT_ID = '5d0c3f58-2f2c-4a64-9a43-0e7f4a3a9a11';
const AUTHOR_ID = '0b9f3c1e-6d7a-4f0e-8a51-2f6b8d3c9e47';
const BLOCKED_AT = '2030-06-15T10:20:30+00:00';

/** The dialog and the screen each draw a toast viewport, so a message can appear twice. */
async function expectToast(message: string | RegExp) {
  await waitFor(() => expect(screen.getAllByText(message).length).toBeGreaterThan(0));
}

function renderReport(onClose = jest.fn()) {
  return renderWithProviders(
    <ReportDialog visible targetType="comment" targetId={COMMENT_ID} subject="comentário" authorName="Carla" onClose={onClose} />,
  );
}

async function sendReport(reasonLabel = 'Assédio ou ofensa') {
  const user = userEvent.setup();
  await user.press(screen.getByRole('radio', { name: reasonLabel }));
  await user.press(screen.getByRole('button', { name: 'Enviar denúncia' }));
  return user;
}

describe('Denunciar', () => {
  it('sends the reason and the optional text, then thanks and offers to block the author too', async () => {
    onRequest('POST', '/api/v1/reports', { status: 201, body: { id: AUTHOR_ID, ownerAccountId: AUTHOR_ID } });
    await renderReport();
    const user = userEvent.setup();

    await user.type(screen.getByLabelText('Detalhes (opcional)'), 'ofendeu outra pessoa');
    await sendReport();

    await expectToast('Denúncia enviada. Obrigado.');
    expect(sentRequests('POST', '/api/v1/reports')[0].body).toEqual({
      targetType: 'comment',
      targetId: COMMENT_ID,
      reason: 'harassment',
      details: 'ofendeu outra pessoa',
    });
    expect(screen.getByRole('button', { name: 'Bloquear Carla também' })).toBeOnTheScreen();
  });

  it('does not enable the send button before a reason is chosen and sends no text when it is blank', async () => {
    onRequest('POST', '/api/v1/reports', { status: 201, body: { id: AUTHOR_ID, ownerAccountId: AUTHOR_ID } });
    await renderReport();

    expect(screen.getByRole('button', { name: 'Enviar denúncia' })).toBeDisabled();
    await sendReport('Spam ou propaganda');

    await waitFor(() => expect(sentRequests('POST', '/api/v1/reports')).toHaveLength(1));
    expect(sentRequests('POST', '/api/v1/reports')[0].body).toMatchObject({ reason: 'spam', details: null });
  });

  it('blocks the author after the report with the id the API answered and closes', async () => {
    onRequest('POST', '/api/v1/reports', { status: 201, body: { id: AUTHOR_ID, ownerAccountId: AUTHOR_ID } });
    onRequest('PUT', `/api/v1/blocks/${AUTHOR_ID}`, { status: 204 });
    const onClose = jest.fn();
    await renderReport(onClose);

    const user = await sendReport();
    await user.press(await screen.findByRole('button', { name: 'Bloquear Carla também' }));

    await waitFor(() => expect(onClose).toHaveBeenCalled());
    expect(sentRequests('PUT', `/api/v1/blocks/${AUTHOR_ID}`)).toHaveLength(1);
  });

  it.each([
    [429, 'Você enviou muitas denúncias. Tente de novo mais tarde.'],
    [404, 'Este conteúdo não está mais disponível para denunciar.'],
    [500, 'Não foi possível enviar a denúncia. Tente de novo.'],
  ])('answers %s with its own message and keeps the sheet to try again', async (status, message) => {
    onRequest('POST', '/api/v1/reports', { status, body: { title: 'x' } });
    await renderReport();

    await sendReport();

    await expectToast(message);
    expect(screen.getByRole('button', { name: 'Enviar denúncia' })).toBeOnTheScreen();
  });

  it('says so when the network fails', async () => {
    failNetwork();
    await renderReport();

    await sendReport();

    await expectToast('Não foi possível enviar a denúncia. Tente de novo.');
  });
});

describe('Bloquear', () => {
  it('asks first, explains the effect, blocks and reloads what is on screen', async () => {
    onRequest('PUT', `/api/v1/blocks/${AUTHOR_ID}`, { status: 204 });
    const onClose = jest.fn();
    const { queryClient } = await renderWithProviders(
      <BlockPersonDialog visible accountId={AUTHOR_ID} displayName="Carla" onClose={onClose} />,
    );
    const invalidate = jest.spyOn(queryClient, 'invalidateQueries');

    expect(screen.getByText('Bloquear Carla?')).toBeOnTheScreen();
    expect(screen.getByText(/A amizade, se houver, será desfeita/)).toBeOnTheScreen();
    await userEvent.setup().press(screen.getByRole('button', { name: 'Bloquear' }));

    await waitFor(() => expect(onClose).toHaveBeenCalled());
    expect(invalidate).toHaveBeenCalled();
    await expectToast(/Você bloqueou Carla/);
  });

  it('keeps the dialog and says so when the block fails', async () => {
    onRequest('PUT', `/api/v1/blocks/${AUTHOR_ID}`, { status: 404, body: { title: 'x' } });
    const onClose = jest.fn();
    await renderWithProviders(<BlockPersonDialog visible accountId={AUTHOR_ID} displayName="Carla" onClose={onClose} />);

    await userEvent.setup().press(screen.getByRole('button', { name: 'Bloquear' }));

    await expectToast('Não foi possível bloquear esta pessoa. Tente de novo.');
    expect(onClose).not.toHaveBeenCalled();
  });
});

const BLOCKS_PAGE_1 = '/api/v1/blocks?page=1&pageSize=20';

type BlockedPersonBody = { accountId: string; displayName: string; avatarKey: string | null; blockedAt: string };

function blockedPage(items: BlockedPersonBody[], page = 1, totalCount = items.length) {
  return { items, page, pageSize: 20, totalCount };
}

describe('Pessoas bloqueadas', () => {
  it('shows 20 people per page and goes to the next page', async () => {
    const people = Array.from({ length: 20 }, (_, index) => ({
      accountId: `00000000-0000-4000-8000-${String(index).padStart(12, '0')}`,
      displayName: `Pessoa ${index + 1}`,
      avatarKey: null,
      blockedAt: BLOCKED_AT,
    }));
    onRequest('GET', BLOCKS_PAGE_1, { body: blockedPage(people, 1, 21) });
    onRequest('GET', '/api/v1/blocks?page=2&pageSize=20', {
      body: blockedPage([{ accountId: AUTHOR_ID, displayName: 'Carla', avatarKey: null, blockedAt: BLOCKED_AT }], 2, 21),
    });
    await renderWithProviders(<BlockedPeopleScreen />);

    expect(await screen.findByText('Pessoa 20')).toBeOnTheScreen();
    expect(screen.queryByText('Carla')).not.toBeOnTheScreen();
    await userEvent.setup().press(screen.getByRole('button', { name: 'Próxima página de pessoas bloqueadas' }));

    expect(await screen.findByText('Carla')).toBeOnTheScreen();
    expect(screen.queryByText('Pessoa 1')).not.toBeOnTheScreen();
  });

  it('goes back one page after unblocking the last person of a later page', async () => {
    const people = Array.from({ length: 20 }, (_, index) => ({
      accountId: `00000000-0000-4000-8000-${String(index).padStart(12, '0')}`,
      displayName: `Pessoa ${index + 1}`,
      avatarKey: null,
      blockedAt: BLOCKED_AT,
    }));
    const carla = { accountId: AUTHOR_ID, displayName: 'Carla', avatarKey: null, blockedAt: BLOCKED_AT };
    onRequest('GET', BLOCKS_PAGE_1, { body: blockedPage(people, 1, 21) });
    onRequest('GET', BLOCKS_PAGE_1, { body: blockedPage(people, 1, 20) });
    onRequest('GET', '/api/v1/blocks?page=2&pageSize=20', { body: blockedPage([carla], 2, 21) });
    onRequest('GET', '/api/v1/blocks?page=2&pageSize=20', { body: blockedPage([], 2, 20) });
    onRequest('DELETE', `/api/v1/blocks/${AUTHOR_ID}`, { status: 204 });
    await renderWithProviders(<BlockedPeopleScreen />);
    const user = userEvent.setup();

    await user.press(await screen.findByRole('button', { name: 'Próxima página de pessoas bloqueadas' }));
    await user.press(await screen.findByRole('button', { name: 'Desbloquear Carla' }));

    expect(await screen.findByText('Pessoa 1')).toBeOnTheScreen();
    expect(screen.queryByText('Carla')).not.toBeOnTheScreen();
  });

  it('lists the blocked people and lifts a block', async () => {
    onRequest('GET', BLOCKS_PAGE_1, { body: blockedPage([{ accountId: AUTHOR_ID, displayName: 'Carla', avatarKey: null, blockedAt: BLOCKED_AT }]) });
    onRequest('GET', BLOCKS_PAGE_1, { body: blockedPage([]) });
    onRequest('DELETE', `/api/v1/blocks/${AUTHOR_ID}`, { status: 204 });
    await renderWithProviders(<BlockedPeopleScreen />);

    expect(await screen.findByText('Carla')).toBeOnTheScreen();
    await userEvent.setup().press(screen.getByRole('button', { name: 'Desbloquear Carla' }));

    expect(await screen.findByText('Pessoa desbloqueada.')).toBeOnTheScreen();
    expect(await screen.findByText('Você não bloqueou ninguém.')).toBeOnTheScreen();
    expect(sentRequests('DELETE', `/api/v1/blocks/${AUTHOR_ID}`)).toHaveLength(1);
  });

  it('shows the empty state with how to block someone', async () => {
    onRequest('GET', BLOCKS_PAGE_1, { body: blockedPage([]) });
    await renderWithProviders(<BlockedPeopleScreen />);

    expect(await screen.findByText('Você não bloqueou ninguém.')).toBeOnTheScreen();
    expect(screen.getByText('Para bloquear alguém, abra o perfil da pessoa.')).toBeOnTheScreen();
  });

  it('shows the error with a retry', async () => {
    onRequest('GET', BLOCKS_PAGE_1, { status: 500, body: { title: 'x' } });
    onRequest('GET', BLOCKS_PAGE_1, { body: blockedPage([{ accountId: AUTHOR_ID, displayName: 'Carla', avatarKey: null, blockedAt: BLOCKED_AT }]) });
    await renderWithProviders(<BlockedPeopleScreen />);

    await userEvent.setup().press(await screen.findByRole('button', { name: 'Tentar novamente' }));

    expect(await screen.findByText('Carla')).toBeOnTheScreen();
  });
});

describe('Denunciar no comentário', () => {
  const comment = (overrides: Partial<CommentItem> = {}): CommentItem => ({
    id: COMMENT_ID,
    targetId: AUTHOR_ID,
    targetType: 'movie',
    seriesId: null,
    authorName: 'Carla',
    content: 'texto',
    containsSpoiler: false,
    possibleSpoiler: false,
    audience: 'public',
    moderationStatus: 'published',
    isOwn: false,
    createdAt: BLOCKED_AT,
    updatedAt: BLOCKED_AT,
    authorAvatarKey: null,
    ...overrides,
  });
  const noop = () => {};
  const renderCard = (item: CommentItem, onReport?: () => void) =>
    renderWithProviders(
      <CommentCard comment={item} isRevealing={false} isDeleting={false} onReveal={noop} onEdit={noop} onDelete={noop} onReport={onReport} />,
    );

  it("offers the report only on the published comments of other people", async () => {
    const onReport = jest.fn();
    await renderCard(comment(), onReport);
    await userEvent.setup().press(screen.getByRole('button', { name: 'Denunciar comentário' }));
    expect(onReport).toHaveBeenCalledTimes(1);
  });

  it.each([
    ['own comment', { isOwn: true }],
    ['pending comment', { moderationStatus: 'pending' as const }],
    ['blocked comment', { moderationStatus: 'blocked' as const }],
  ])('does not offer it on a %s', async (_, overrides) => {
    await renderCard(comment(overrides), jest.fn());
    expect(screen.queryByRole('button', { name: 'Denunciar comentário' })).not.toBeOnTheScreen();
  });
});
