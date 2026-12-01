import { useRouter } from 'expo-router';
import { useState } from 'react';
import { Pressable, StyleSheet, View } from 'react-native';

import { SectionState } from '@/components/feedback/section-state';
import { Carousel, Poster, SectionHeader, SegmentedControl, Text } from '@/components/ui';
import type { CatalogTitle } from '@/features/catalog/api/catalog-api';
import { type CalendarEpisode, type CalendarFilter, useUpcomingCalendar } from '@/features/home/hooks/use-upcoming-calendar';
import { formatDayMonthShort, formatDaysUntil, formatEpisodeCode, formatWeekdayShort, localDateKey } from '@/lib/format';
import { colors, dimensions, spacing } from '@/theme/tokens';

/**
 * Upcoming episodes of the tracked series as a carousel of stills, like the other Home rows (spec
 * 0033, R7–R9): the episode image (or the series one), the series, the code and how long until it airs.
 */
export function UpcomingCalendarSection() {
  const [filter, setFilter] = useState<CalendarFilter>('all');
  const { episodes, visibleEpisodes, titleBySeries, loading, failed, retry } = useUpcomingCalendar(filter);

  return (
    <View style={styles.section}>
      <SectionHeader title="Próximos episódios" />
      <SegmentedControl
        accessibilityLabel="Filtrar próximos episódios"
        options={[
          { value: 'all', label: 'Todos' },
          { value: 'premiere', label: 'Estreias' },
          { value: 'final', label: 'Finais' },
        ]}
        value={filter}
        onChange={setFilter}
      />
      <SectionState
        loading={loading}
        skeleton="stills"
        loadingLabel="Carregando próximos episódios"
        error={failed ? { message: 'Não deu para carregar os próximos episódios. Tente de novo.', onRetry: retry } : null}
        empty={visibleEpisodes.length === 0 ? {
          title: episodes.length === 0 ? 'Nenhum episódio com data marcada' : 'Nenhum episódio neste filtro',
          description: episodes.length === 0
            ? 'Quando uma série que você acompanha anunciar a data do próximo episódio, ele aparece aqui.'
            : 'Troque o filtro para ver os outros episódios.',
        } : null}
      >
        <Carousel
          data={visibleEpisodes}
          keyExtractor={(episode) => episode.episodeId}
          accessibilityLabel="Próximos episódios das séries acompanhadas"
          renderItem={({ item }) => (
            <UpcomingEpisodeCard episode={item} series={titleBySeries.get(item.series.seriesId)} />
          )}
        />
      </SectionState>
    </View>
  );
}

function UpcomingEpisodeCard({ episode, series }: { episode: CalendarEpisode; series: CatalogTitle | undefined }) {
  const router = useRouter();
  const title = series?.title ?? 'Série acompanhada';
  const date = new Date(`${episode.releaseDate}T12:00:00`);
  const today = localDateKey(new Date()) === episode.releaseDate;
  const kind = episode.episodeNumber === 1 ? 'Estreia' : episode.episodeNumber === episode.lastEpisodeNumber ? 'Final' : null;
  const code = formatEpisodeCode(episode.seasonNumber, episode.episodeNumber);
  const until = formatDaysUntil(episode.releaseDate);
  const day = `${formatWeekdayShort(date)} ${formatDayMonthShort(date)}`;
  const image = episode.stillUrl ?? series?.backdropUrl ?? series?.posterUrl ?? null;

  return (
    <Pressable
      accessibilityRole="link"
      accessibilityLabel={`${title}, ${code}${kind ? `, ${kind.toLowerCase()} da temporada` : ''}, ${until.toLowerCase()}, ${day}`}
      onPress={() => {
        if (episode.series.provider && episode.series.externalId) {
          router.push(`/title/${episode.series.provider}/series/${encodeURIComponent(episode.series.externalId)}`);
        }
      }}
      style={({ pressed }) => [styles.card, pressed && styles.pressed]}
    >
      <Poster uri={image} title={title} size="still" decorative />
      <View style={styles.copy}>
        <Text variant="caption" tone={today ? 'brand' : 'secondary'} weight="semiBold" numeric numberOfLines={1}>
          {today ? until : `${until} · ${day}`}
        </Text>
        <Text variant="bodySmall" weight="semiBold" numberOfLines={1}>
          {title}
        </Text>
        <Text variant="caption" tone="secondary" numeric numberOfLines={1}>
          {kind ? `${code}, ${kind.toLowerCase()} da temporada` : `${code}, ${episode.episodeTitle}`}
        </Text>
      </View>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  section: { gap: spacing.small },
  card: { width: dimensions.stillWidth, gap: spacing.small },
  copy: { gap: spacing.extraSmall / 2 },
  pressed: { backgroundColor: colors.surface },
});
