import { Redirect, useRouter } from 'expo-router';
import { useState } from 'react';
import { StyleSheet, View } from 'react-native';

import { SectionState } from '@/components/feedback/section-state';
import { HeaderActions, ScreenHeader } from '@/components/navigation/screen-header';
import { EmptyState, Screen } from '@/components/ui';
import { DiscoveryFeedSection } from '@/features/home/components/discovery-feed-section';
import { FavoriteTitleSection } from '@/features/home/components/favorite-title-section';
import { HomeContentTabs, type HomeContentType } from '@/features/home/components/home-content-tabs';
import { StartWatchingSection } from '@/features/home/components/start-watching-section';
import { TrackedSeriesSection } from '@/features/home/components/tracked-series-section';
import { UpcomingCalendarSection } from '@/features/home/components/upcoming-calendar-section';
import { useOnboardingPreferences } from '@/features/onboarding/hooks/use-onboarding-preferences';
import { spacing } from '@/theme/tokens';

/**
 * Início: what is in progress first (continue, start, next episodes), discovery after. Each
 * section loads and fails on its own, so one failure never blanks the screen.
 */
export default function HomeScreen() {
  const router = useRouter();
  const [contentType, setContentType] = useState<HomeContentType>('series');
  const onboarding = useOnboardingPreferences('Não deu para carregar suas preferências. Tente de novo.', true);
  const label = contentType === 'movie' ? 'Filmes' : 'Séries';

  if (onboarding.data && !onboarding.data.isComplete) {
    return <Redirect href="/onboarding" />;
  }

  const genreIds = contentType === 'movie' ? onboarding.data?.movieGenreIds ?? [] : onboarding.data?.seriesGenreIds ?? [];

  return (
    <Screen gap="large">
      <ScreenHeader brand title={label} actions={<HeaderActions avatar />} />
      <HomeContentTabs selected={contentType} onSelect={setContentType} />
      <SectionState
        loading={onboarding.isPending}
        skeleton="carousel"
        loadingLabel="Preparando o Início"
        error={onboarding.isError ? {
          message: 'Não deu para abrir o Início. Verifique a conexão e tente de novo.',
          onRetry: () => void onboarding.refetch(),
          retrying: onboarding.isRefetching,
        } : null}
      >
        <View style={styles.sections}>
          {contentType === 'series' ? (
            <>
              <TrackedSeriesSection onOpenTracking={() => router.navigate({ pathname: '/lists', params: { section: 'tracking' } })} />
              <StartWatchingSection />
              <UpcomingCalendarSection />
            </>
          ) : (
            <FavoriteTitleSection type="movie" title="Quero assistir" collection="watchlist" />
          )}
          <DiscoveryFeedSection title="Em alta" type={contentType} category="popular" />
          <FavoriteTitleSection type={contentType} title={contentType === 'movie' ? 'Seus filmes favoritos' : 'Suas séries favoritas'} />
          {genreIds.length > 0 ? (
            <DiscoveryFeedSection title="Para você" type={contentType} category="popular" genreIds={genreIds} />
          ) : (
            <EmptyState
              title="Diga do que você gosta"
              description="Escolha gêneros para receber sugestões mais próximas do seu gosto."
              action={{ label: 'Escolher gêneros', onPress: () => router.push({ pathname: '/onboarding', params: { edit: '1' } }) }}
            />
          )}
          <DiscoveryFeedSection
            title={contentType === 'movie' ? 'Próximos lançamentos' : 'Estreias de séries'}
            type={contentType}
            category="upcoming"
          />
        </View>
      </SectionState>
    </Screen>
  );
}

const styles = StyleSheet.create({
  sections: { gap: spacing.extraLarge },
});
