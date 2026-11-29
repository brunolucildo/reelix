import { screen, waitFor } from '@testing-library/react-native';

import OnboardingScreen from '@/app/onboarding';
import { onRequest } from '@/test-utils/fake-fetch';
import { mockRouter } from '@/test-utils/router-mock';
import { renderWithProviders } from '@/test-utils/render';

const preferences = (overrides: Record<string, unknown>) => ({
  isComplete: false,
  currentStep: 'welcome',
  movieGenreIds: [],
  seriesGenreIds: [],
  favoriteMovieIds: [],
  favoriteSeriesIds: [],
  ...overrides,
});

describe('onboarding', () => {
  it('resumes at the saved step', async () => {
    onRequest('GET', '/api/v1/onboarding', { body: preferences({ currentStep: 'genres', movieGenreIds: [18] }) });
    onRequest('GET', '/api/v1/catalog/genres?type=movie&provider=tmdb&language=pt-BR', {
      body: [{ id: 18, name: 'Drama' }, { id: 35, name: 'Comédia' }],
    });
    onRequest('GET', '/api/v1/catalog/genres?type=series&provider=tmdb&language=pt-BR', { body: [{ id: 18, name: 'Drama' }] });

    await renderWithProviders(<OnboardingScreen />);

    expect(await screen.findByText('Etapa 2 de 5')).toBeOnTheScreen();
    expect(screen.getByRole('header', { name: 'Que tipo de história te prende?' })).toBeOnTheScreen();
    expect(await screen.findByRole('checkbox', { name: 'Drama', checked: true })).toBeOnTheScreen();
    expect(screen.getByRole('checkbox', { name: 'Comédia', checked: false })).toBeOnTheScreen();
  });

  it('sends a finished onboarding to the Home', async () => {
    onRequest('GET', '/api/v1/onboarding', { body: preferences({ isComplete: true, currentStep: 'completed' }) });

    await renderWithProviders(<OnboardingScreen />);

    await waitFor(() => expect(mockRouter.replace).toHaveBeenCalledWith('/home'));
  });
});
