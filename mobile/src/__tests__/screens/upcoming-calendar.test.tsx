import { screen, userEvent } from '@testing-library/react-native';

import { UpcomingCalendarSection } from '@/features/home/components/upcoming-calendar-section';
import { localDateKey } from '@/lib/format';
import { onRequest } from '@/test-utils/fake-fetch';
import { renderWithProviders } from '@/test-utils/render';

const SERIES_ID = '00000000-0000-4000-8000-000000000001';
const SEASON_ID = '00000000-0000-4000-8000-000000000002';

function daysFromNow(days: number): string {
  const date = new Date();
  date.setDate(date.getDate() + days);
  return localDateKey(date);
}

function episode(number: number, releaseDate: string, stillUrl: string | null) {
  return {
    id: `00000000-0000-4000-9000-${String(number).padStart(12, '0')}`,
    externalId: `ep-${number}`,
    episodeNumber: number,
    stillUrl,
    title: `Capítulo ${number}`,
    overview: null,
    releaseDate,
    runtimeMinutes: 50,
  };
}

function registerSeries() {
  onRequest('GET', '/api/v1/tracking/series?page=1&pageSize=100', {
    body: {
      items: [{ seriesId: SERIES_ID, watchedEpisodeCount: 3, provider: 'tmdb', externalId: '95396' }],
      page: 1,
      pageSize: 100,
      totalCount: 1,
    },
  });
  onRequest('GET', '/api/v1/catalog/tmdb/series/95396?language=pt-BR', {
    body: {
      id: SERIES_ID,
      provider: 'tmdb',
      externalId: '95396',
      contentType: 'series',
      title: 'Ruptura',
      originalTitle: 'Severance',
      overview: null,
      genres: [],
      releaseDate: '2022-02-18',
      originalLanguage: 'en',
      runtimeMinutes: null,
      posterUrl: 'https://image.example/poster.jpg',
      backdropUrl: 'https://image.example/backdrop.jpg',
    },
  });
  onRequest('GET', '/api/v1/catalog/tmdb/series/95396/seasons?language=pt-BR', {
    body: [{ seasonNumber: 2, title: 'Temporada 2', releaseDate: '2025-01-17' }],
  });
  onRequest('GET', '/api/v1/catalog/tmdb/series/95396/seasons/2?language=pt-BR', {
    body: {
      id: SEASON_ID,
      seriesId: SERIES_ID,
      provider: 'tmdb',
      externalSeriesId: '95396',
      title: 'Temporada 2',
      seasonNumber: 2,
      releaseDate: '2025-01-17',
      episodes: [
        episode(1, daysFromNow(-30), 'https://image.example/still-1.jpg'),
        episode(5, daysFromNow(0), 'https://image.example/still-5.jpg'),
        episode(6, daysFromNow(1), null),
        episode(10, daysFromNow(3), null),
      ],
    },
  });
}

describe('Próximos episódios (spec 0033, R7–R11)', () => {
  it('lists the upcoming episodes as cards with how long until each one airs', async () => {
    registerSeries();
    await renderWithProviders(<UpcomingCalendarSection />);

    expect(await screen.findByLabelText('Próximos episódios das séries acompanhadas')).toBeOnTheScreen();
    expect(screen.getByText('Hoje')).toBeOnTheScreen();
    expect(screen.getByText(/^Amanhã · /)).toBeOnTheScreen();
    expect(screen.getByText(/^Em 3 dias · /)).toBeOnTheScreen();
    expect(screen.getByText('T2 E10, final da temporada')).toBeOnTheScreen();
    // The episode that already aired is not upcoming.
    expect(screen.queryByText(/T2 E1,/)).not.toBeOnTheScreen();
    expect(screen.getByRole('link', { name: /^Ruptura, T2 E10, final da temporada, em 3 dias, / })).toBeOnTheScreen();
  });

  it('keeps only the season finales with the "Finais" filter', async () => {
    registerSeries();
    await renderWithProviders(<UpcomingCalendarSection />);
    await screen.findByText('Hoje');

    await userEvent.setup().press(screen.getByRole('tab', { name: 'Finais' }));

    expect(await screen.findByText(/^Em 3 dias · /)).toBeOnTheScreen();
    expect(screen.queryByText('Hoje')).not.toBeOnTheScreen();
  });
});
