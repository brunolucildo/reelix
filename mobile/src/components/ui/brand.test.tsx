import { screen } from '@testing-library/react-native';
import { withRepeat } from 'react-native-reanimated';

import { SectionState } from '@/components/feedback/section-state';
import { ScreenHeader } from '@/components/navigation/screen-header';
import { BrandMark, EmptyState, LoadingState } from '@/components/ui';
import { useReducedMotion } from '@/lib/use-reduced-motion';
import { renderWithProviders } from '@/test-utils/render';

jest.mock('@/lib/use-reduced-motion', () => ({
  ...jest.requireActual('@/lib/use-reduced-motion'),
  useReducedMotion: jest.fn(() => false),
}));

jest.mock('react-native-reanimated', () => {
  const actual = jest.requireActual('react-native-reanimated');
  return { __esModule: true, ...actual, withRepeat: jest.fn(actual.withRepeat) };
});

// The kit SVGs render as empty views in Jest (jest/svg-mock.tsx), so the brand is found by its
// testID; what screen readers get is asserted by role and name.

beforeEach(() => {
  (useReducedMotion as jest.Mock).mockReturnValue(false);
  (withRepeat as jest.Mock).mockClear();
});

describe('BrandMark', () => {
  it('is hidden from screen readers by default', async () => {
    await renderWithProviders(<BrandMark variant="symbol" testID="brand" />);

    expect(screen.getByTestId('brand', { includeHiddenElements: true })).not.toBeVisible();
    expect(screen.queryByRole('image')).toBeNull();
  });

  it('is announced as an image when it carries a name', async () => {
    await renderWithProviders(<BrandMark variant="white" label="Reelix" />);

    expect(screen.getByRole('image', { name: 'Reelix' })).toBeOnTheScreen();
  });
});

describe('ScreenHeader', () => {
  it('shows the brand symbol beside the title of a tab and keeps the title the one header', async () => {
    await renderWithProviders(<ScreenHeader brand title="Minha Lista" />);

    expect(screen.getByTestId('screen-header-brand', { includeHiddenElements: true })).toBeOnTheScreen();
    expect(screen.getAllByRole('header')).toHaveLength(1);
    expect(screen.getByRole('header', { name: 'Minha Lista' })).toBeOnTheScreen();
  });

  it('has no brand symbol on a stacked screen', async () => {
    await renderWithProviders(<ScreenHeader title="Episódio" back />);

    expect(screen.queryByTestId('screen-header-brand', { includeHiddenElements: true })).toBeNull();
  });
});

describe('LoadingState', () => {
  it('full screen: the splash logo, pulsing, and a named wait announced politely', async () => {
    await renderWithProviders(<LoadingState variant="fullscreen" label="Carregando sua sessão" />);

    const wait = screen.getByRole('progressbar', { name: 'Carregando sua sessão' });
    expect(wait).toBeBusy();
    expect(wait.props.accessibilityLiveRegion).toBe('polite');
    expect(screen.getByText('Carregando sua sessão')).toBeOnTheScreen();
    expect(screen.getByTestId('loading-state-logo', { includeHiddenElements: true })).toBeOnTheScreen();
    expect(withRepeat).toHaveBeenCalled();
  });

  it('full screen with reduce motion on: the logo stays still', async () => {
    (useReducedMotion as jest.Mock).mockReturnValue(true);
    await renderWithProviders(<LoadingState variant="fullscreen" label="Carregando" hideLabel />);

    expect(screen.getByRole('progressbar', { name: 'Carregando' })).toBeOnTheScreen();
    expect(screen.queryByText('Carregando')).toBeNull();
    expect(withRepeat).not.toHaveBeenCalled();
  });

  it('inline: still the spinner with its message, no logo', async () => {
    await renderWithProviders(<LoadingState label="Carregando suas listas" />);

    expect(screen.getByText('Carregando suas listas')).toBeOnTheScreen();
    expect(screen.queryByTestId('loading-state-logo', { includeHiddenElements: true })).toBeNull();
  });
});

describe('EmptyState and SectionState', () => {
  it('a screen-level empty state shows the brand symbol, hidden from screen readers', async () => {
    await renderWithProviders(<EmptyState brand title="Nenhum aviso por aqui" />);

    expect(screen.getByTestId('empty-state-brand', { includeHiddenElements: true })).toBeOnTheScreen();
    expect(screen.queryByRole('image')).toBeNull();
    expect(screen.getByText('Nenhum aviso por aqui')).toBeOnTheScreen();
  });

  it('a section empty state stays text only', async () => {
    await renderWithProviders(<EmptyState title="Nada por aqui agora" />);

    expect(screen.queryByTestId('empty-state-brand', { includeHiddenElements: true })).toBeNull();
  });

  it('SectionState passes the brand of its empty state through', async () => {
    await renderWithProviders(
      <SectionState loading={false} loadingLabel="Carregando" empty={{ brand: true, title: 'Nenhuma lista ainda' }} />,
    );

    expect(screen.getByText('Nenhuma lista ainda')).toBeOnTheScreen();
    expect(screen.getByTestId('empty-state-brand', { includeHiddenElements: true })).toBeOnTheScreen();
  });
});
