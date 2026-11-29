import { useRouter } from 'expo-router';
import { Pressable, StyleSheet, View } from 'react-native';

import { SectionState } from '@/components/feedback/section-state';
import { Carousel, FilmStripProgress, Poster, SectionHeader, Skeleton, Text } from '@/components/ui';
import { useContinueWatchingCard } from '@/features/home/hooks/use-continue-watching';
import type { TrackedSeriesPage } from '@/features/tracking/api/tracking-api';
import { useTrackedSeries } from '@/features/tracking/hooks/use-tracking';
import { formatEpisodeCode } from '@/lib/format';
import { colors, dimensions, spacing } from '@/theme/tokens';

type Props = {
  onOpenTracking: () => void;
};

/** "Continuar assistindo": the tracked series, each with its progress drawn as the film strip. */
export function TrackedSeriesSection({ onOpenTracking }: Props) {
  const router = useRouter();
  const series = useTrackedSeries(1, 8);
  const items = series.data?.items ?? [];

  return (
    <View style={styles.section}>
      <SectionHeader
        title="Continuar assistindo"
        action={items.length > 0 ? { label: 'Ver tudo', onPress: onOpenTracking } : undefined}
      />
      <SectionState
        loading={series.isPending}
        loadingLabel="Carregando Continuar assistindo"
        error={series.isError && !series.data ? {
          message: 'Não deu para carregar suas séries. Verifique a conexão e tente de novo.',
          onRetry: () => void series.refetch(),
          retrying: series.isRefetching,
        } : null}
        empty={items.length === 0 ? {
          title: 'Nada em andamento ainda',
          description: 'Busque uma série e marque o primeiro episódio para continuar daqui.',
          action: { label: 'Buscar séries', onPress: () => router.navigate({ pathname: '/search', params: { type: 'series' } }) },
        } : null}
      >
        <Carousel
          data={items}
          keyExtractor={(item) => item.seriesId}
          renderItem={({ item }) => <ContinueCard item={item} />}
          accessibilityLabel="Séries em andamento"
        />
      </SectionState>
    </View>
  );
}

function ContinueCard({ item }: { item: TrackedSeriesPage['items'][number] }) {
  const router = useRouter();
  const { title, season, progress } = useContinueWatchingCard(item);

  if (!title.data) {
    return (
      <View style={styles.card}>
        <Skeleton width={dimensions.posterWidth} height={dimensions.posterHeight} />
        <Skeleton width="80%" height={spacing.medium} />
      </View>
    );
  }

  const code = season.data ? formatEpisodeCode(season.data.number, season.data.episode?.episodeNumber) : null;
  const watched = progress.data?.watchedEpisodeCount ?? item.watchedEpisodeCount;
  const available = progress.data?.availableEpisodeCount;

  return (
    <Pressable
      accessibilityRole="link"
      accessibilityLabel={`Continuar ${title.data.title}${code ? `, último visto ${code}` : ''}`}
      onPress={() => router.push(`/title/${title.data.provider}/series/${encodeURIComponent(title.data.externalId)}`)}
      style={({ pressed }) => [styles.card, pressed && styles.pressed]}
    >
      <Poster uri={title.data.posterUrl} title={title.data.title} decorative />
      <Text variant="bodySmall" weight="semiBold" numberOfLines={1}>
        {title.data.title}
      </Text>
      {code ? (
        <Text variant="caption" tone="secondary" numeric>
          Último visto {code}
        </Text>
      ) : null}
      {available ? (
        <FilmStripProgress watched={watched} total={available} label={`Episódios vistos de ${title.data.title}`} />
      ) : (
        <Text variant="caption" tone="secondary" numeric>
          {watched} episódios vistos
        </Text>
      )}
    </Pressable>
  );
}

const styles = StyleSheet.create({
  section: { gap: spacing.small },
  card: { width: dimensions.posterWidth, gap: spacing.small },
  pressed: { backgroundColor: colors.surface },
});
