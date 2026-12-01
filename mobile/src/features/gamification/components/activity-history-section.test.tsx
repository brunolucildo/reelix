import { screen, userEvent } from '@testing-library/react-native';
import { useState } from 'react';

import { ActivityHistorySection } from '@/features/gamification/components/activity-history-section';
import { ACTIVITY_PAGE_SIZE } from '@/features/gamification/hooks/use-gamification-screen';
import { useTrackingHistory } from '@/features/tracking/hooks/use-tracking';
import { onRequest } from '@/test-utils/fake-fetch';
import { renderWithProviders } from '@/test-utils/render';

const historyPath = (page: number) => `/api/v1/tracking/history?page=${page}&pageSize=10&sort=newest`;

function entry(index: number) {
  return {
    id: `00000000-0000-4000-8000-${String(index).padStart(12, '0')}`,
    type: 'movie' as const,
    targetId: `00000000-0000-4000-9000-${String(index).padStart(12, '0')}`,
    seriesId: null,
    watchedAt: '2030-06-15T10:00:00+00:00',
    provider: null,
    externalId: null,
    seriesExternalId: null,
  };
}

function historyPage(page: number, count: number, totalCount: number) {
  return {
    items: Array.from({ length: count }, (_, index) => entry((page - 1) * 10 + index)),
    page,
    pageSize: 10,
    totalCount,
  };
}

/** The section wired as the gamification screen does, without the rest of the screen. */
function Harness() {
  const [page, setPage] = useState(1);
  const history = useTrackingHistory(page, ACTIVITY_PAGE_SIZE);
  const items = history.data?.items ?? [];
  const groups = items.length > 0 ? [{ key: 'june', label: 'junho de 2030', items }] : [];
  return <ActivityHistorySection history={history} groups={groups} titleById={new Map()} page={page} onPageChange={setPage} />;
}

describe('Atividade recente (spec 0033, R1)', () => {
  it('shows 10 entries per page and walks to the last page', async () => {
    onRequest('GET', historyPath(1), { body: historyPage(1, 10, 25) });
    onRequest('GET', historyPath(2), { body: historyPage(2, 10, 25) });
    onRequest('GET', historyPath(3), { body: historyPage(3, 5, 25) });
    await renderWithProviders(<Harness />);
    const user = userEvent.setup();

    expect(await screen.findAllByText('Filme assistido')).toHaveLength(10);
    expect(screen.getByText('Página 1 de 3')).toBeOnTheScreen();

    await user.press(screen.getByRole('button', { name: 'Próxima página de atividade recente' }));
    expect(await screen.findByText('Página 2 de 3')).toBeOnTheScreen();
    await user.press(await screen.findByRole('button', { name: 'Próxima página de atividade recente', disabled: false }));

    expect(await screen.findByText('Página 3 de 3')).toBeOnTheScreen();
    expect(screen.getAllByText('Filme assistido')).toHaveLength(5);
  });

  it('shows no pager when everything fits in one page', async () => {
    onRequest('GET', historyPath(1), { body: historyPage(1, 7, 7) });
    await renderWithProviders(<Harness />);

    expect(await screen.findAllByText('Filme assistido')).toHaveLength(7);
    expect(screen.queryByRole('button', { name: 'Próxima página de atividade recente' })).not.toBeOnTheScreen();
  });
});
