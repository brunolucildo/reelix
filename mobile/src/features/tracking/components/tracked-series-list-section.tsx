import { useRouter } from 'expo-router';
import { Pressable, StyleSheet, View } from 'react-native';

import { SectionState } from '@/components/feedback/section-state';
import { FilmStripProgress, Pagination, Poster, Skeleton, Text } from '@/components/ui';
import type { TrackedSeriesPage } from '@/features/tracking/api/tracking-api';
import { useSeriesProgress, useTrackedSeries } from '@/features/tracking/hooks/use-tracking';
import { useTrackedSeriesTitles } from '@/features/tracking/hooks/use-tracking-titles';
import { borderWidths, colors, dimensions, spacing } from '@/theme/tokens';

const PAGE_SIZE = 10;

type Props = {
  page: number;
  onPageChange: (page: number) => void;
  /** The brand symbol on the empty state: only where this list is the whole segment (Minha Lista; spec 0033). */
  brandEmpty?: boolean;
};

/** "Acompanhando": series with at least one watched episode, each with its film-strip progress. */
export function TrackedSeriesListSection({ page, onPageChange, brandEmpty = false }: Props) {
  const router = useRouter();
  const series = useTrackedSeries(page, PAGE_SIZE);
  const items = series.data?.items ?? [];
  const titles = useTrackedSeriesTitles(items);

  return (
    <SectionState
      loading={series.isPending}
      skeleton="rows"
      loadingLabel="Carregando as séries que você acompanha"
      error={series.isError && !series.data ? {
        message: 'Não deu para carregar suas séries. Verifique a conexão e tente de novo.',
        onRetry: () => void series.refetch(),
        retrying: series.isRefetching,
      } : null}
      empty={items.length === 0 ? {
        brand: brandEmpty,
        title: series.data?.totalCount ? 'Nenhuma série nesta página' : 'Nada em andamento ainda',
        description: series.data?.totalCount
          ? 'Volte para a página anterior.'
          : 'Registre um episódio de uma série e ela aparece aqui com o seu progresso.',
        action: series.data?.totalCount ? undefined : { label: 'Buscar séries', onPress: () => router.navigate({ pathname: '/search', params: { type: 'series' } }) },
      } : null}
    >
      <View>
        {items.map((item, index) => (
          <TrackedSeriesRow key={item.seriesId} item={item} title={titles[index]?.data} />
        ))}
        {series.data ? (
          <Pagination
            variant="count"
            label="séries acompanhadas"
            unit="séries"
            page={page}
            pageSize={PAGE_SIZE}
            totalCount={series.data.totalCount}
            isFetching={series.isFetching}
            onChange={onPageChange}
          />
        ) : null}
      </View>
    </SectionState>
  );
}

function TrackedSeriesRow({ item, title }: { item: TrackedSeriesPage['items'][number]; title?: { title: string; posterUrl: string | null; provider: string; externalId: string } }) {
  const router = useRouter();
  const progress = useSeriesProgress(item.seriesId, item.provider ?? 'tmdb');
  const watched = progress.data?.watchedEpisodeCount ?? item.watchedEpisodeCount;
  const available = progress.data?.availableEpisodeCount;
  const name = title?.title ?? 'Série acompanhada';

  return (
    <Pressable
      accessibilityRole="link"
      accessibilityLabel={`${name}, ${watched} episódios vistos${available ? ` de ${available}` : ''}`}
      disabled={!title}
      onPress={() => title && router.push(`/title/${title.provider}/series/${encodeURIComponent(title.externalId)}`)}
      style={({ pressed }) => [styles.row, pressed && styles.pressed]}
    >
      {title ? <Poster uri={title.posterUrl} title={name} size="row" decorative /> : <Skeleton width={dimensions.rowPosterWidth} height={dimensions.rowPosterHeight} />}
      <View style={styles.copy}>
        <Text variant="body" weight="semiBold" numberOfLines={1}>
          {name}
        </Text>
        {available ? (
          <FilmStripProgress watched={watched} total={available} label={`Episódios vistos de ${name}`} />
        ) : (
          <Text variant="caption" tone="secondary" numeric>
            {watched} {watched === 1 ? 'episódio visto' : 'episódios vistos'}
          </Text>
        )}
        {progress.data && progress.data.pendingEpisodeCount != null && progress.data.pendingEpisodeCount > 0 ? (
          <Text variant="caption" tone="secondary" numeric>
            {progress.data.pendingEpisodeCount === 1 ? 'Falta 1 episódio' : `Faltam ${progress.data.pendingEpisodeCount} episódios`}
          </Text>
        ) : progress.data?.isComplete ? (
          <Text variant="caption" tone="secondary">Em dia</Text>
        ) : null}
      </View>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  row: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: spacing.medium,
    paddingVertical: spacing.small,
    borderBottomWidth: borderWidths.thin,
    borderBottomColor: colors.border,
  },
  copy: { flex: 1, gap: spacing.extraSmall },
  pressed: { backgroundColor: colors.surface },
});
