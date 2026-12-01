import { useLocalSearchParams, useRouter } from 'expo-router';
import { StyleSheet, View } from 'react-native';

import { SectionState } from '@/components/feedback/section-state';
import { ScreenHeader } from '@/components/navigation/screen-header';
import { Button, EmptyState, ErrorState, Poster, Screen, Skeleton, Text } from '@/components/ui';
import { isCatalogProvider } from '@/features/catalog/route-params';
import { useCatalogSeason } from '@/features/catalog/hooks/use-catalog-seasons';
import { RatingReviewSection } from '@/features/ratings/components/rating-review-section';
import { usePendingEpisodes } from '@/features/tracking/hooks/use-tracking';
import { formatDateMedium, formatEpisodeCode } from '@/lib/format';
import { useViewerId } from '@/providers/auth-provider';
import { dimensions, spacing } from '@/theme/tokens';

/** An episode: still, code and synopsis, whether the caller watched it, then notes and comments. */
export default function CatalogEpisodeScreen() {
  const router = useRouter();
  const viewerId = useViewerId();
  const params = useLocalSearchParams<{ provider?: string; externalSeriesId?: string; seasonNumber?: string; episodeId?: string }>();
  const provider = isCatalogProvider(params.provider) ? params.provider : null;
  const externalSeriesId = typeof params.externalSeriesId === 'string' ? params.externalSeriesId : null;
  const seasonNumber = typeof params.seasonNumber === 'string' && /^\d{1,3}$/.test(params.seasonNumber) ? Number(params.seasonNumber) : null;
  const episodeId = typeof params.episodeId === 'string' ? params.episodeId : null;
  const isValid = provider !== null && externalSeriesId !== null && seasonNumber !== null && episodeId !== null;

  const season = useCatalogSeason({
    provider,
    externalSeriesId,
    seasonNumber,
    enabled: isValid,
    invalidMessage: 'O endereço deste episódio é inválido.',
    errorMessage: 'Não deu para carregar o episódio. Tente de novo.',
  });
  const pendingEpisodes = usePendingEpisodes(season.data?.seriesId ?? '', seasonNumber ?? -1, provider ?? 'tmdb');
  const isWatched = pendingEpisodes.data !== undefined && !pendingEpisodes.data.some((item) => item.episodeId === episodeId);
  const goBackToSeries = () => router.push(`/title/${provider}/series/${encodeURIComponent(externalSeriesId ?? '')}`);

  if (!isValid) {
    return (
      <Screen>
        <ScreenHeader title="Episódio" back />
        <EmptyState
          brand
          title="Este endereço não leva a um episódio"
          description="O link pode estar incompleto. Abra a série e escolha o episódio."
          action={{ label: 'Buscar séries', onPress: () => router.navigate({ pathname: '/search', params: { type: 'series' } }) }}
        />
      </Screen>
    );
  }

  if (season.isPending) {
    return (
      <Screen>
        <ScreenHeader title="Episódio" back />
        <View accessible accessibilityRole="progressbar" accessibilityLabel="Carregando o episódio" accessibilityLiveRegion="polite" style={styles.loading}>
          <Skeleton width={dimensions.stillWidth * 2} height={dimensions.stillHeight * 2} />
          <Skeleton width="70%" height={spacing.large} />
          <Skeleton height={spacing.extraLarge * 2} />
        </View>
      </Screen>
    );
  }

  if (season.isError || !season.data) {
    return (
      <Screen>
        <ScreenHeader title="Episódio" back />
        <ErrorState message="Não deu para abrir este episódio. Verifique a conexão e tente de novo." onRetry={() => void season.refetch()} retrying={season.isRefetching} />
      </Screen>
    );
  }

  const episode = season.data.episodes.find((item) => item.id === episodeId);
  if (!episode) {
    return (
      <Screen>
        <ScreenHeader title="Episódio" back />
        <EmptyState
          brand
          title="Este episódio não está mais nesta temporada"
          description="O catálogo pode ter reorganizado a temporada. Abra a série para ver a lista atual."
          action={{ label: 'Abrir a série', onPress: goBackToSeries }}
        />
      </Screen>
    );
  }

  const code = formatEpisodeCode(season.data.seasonNumber, episode.episodeNumber);

  return (
    <Screen gap="large">
      <ScreenHeader title={episode.title} subtitle={`${season.data.title ?? `Temporada ${season.data.seasonNumber}`}, ${code}`} back />
      <Poster uri={episode.stillUrl} title={episode.title} size="still" style={styles.still} />
      <View style={styles.facts}>
        {episode.releaseDate ? (
          <Text variant="bodySmall" tone="secondary" numeric>
            Exibido em {formatDateMedium(new Date(`${episode.releaseDate}T12:00:00`))}
            {episode.runtimeMinutes ? `, ${episode.runtimeMinutes} min` : ''}
          </Text>
        ) : null}
        {episode.overview ? <Text variant="body">{episode.overview}</Text> : null}
      </View>
      <SectionState
        loading={pendingEpisodes.isPending}
        skeleton="block"
        loadingLabel="Conferindo se você já viu este episódio"
        error={pendingEpisodes.isError ? {
          message: 'Não deu para conferir se você já viu este episódio.',
          onRetry: () => void pendingEpisodes.refetch(),
          retrying: pendingEpisodes.isRefetching,
        } : null}
      >
        {!isWatched ? (
          <View style={styles.notice}>
            <Text variant="bodySmall" tone="secondary">Para dar nota, marque este episódio como assistido na página da série.</Text>
            <Button label="Abrir a série" variant="secondary" size="sm" onPress={goBackToSeries} />
          </View>
        ) : null}
      </SectionState>
      <RatingReviewSection
        key={`episode:${episode.id}:${viewerId}`}
        targetId={episode.id}
        targetType="episode"
        seriesId={season.data.seriesId}
        allowRating={isWatched}
      />
    </Screen>
  );
}

const styles = StyleSheet.create({
  loading: { gap: spacing.medium },
  still: { width: '100%', height: undefined, aspectRatio: dimensions.stillWidth / dimensions.stillHeight },
  facts: { gap: spacing.small },
  notice: { gap: spacing.small, alignItems: 'flex-start' },
});
