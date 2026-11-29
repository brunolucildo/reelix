import { useRouter } from 'expo-router';
import { useState } from 'react';
import { Pressable, StyleSheet, View } from 'react-native';

import { SectionState } from '@/components/feedback/section-state';
import { SectionHeader, SegmentedControl, Text } from '@/components/ui';
import { type CalendarEpisode, type CalendarFilter, useUpcomingCalendar } from '@/features/home/hooks/use-upcoming-calendar';
import { formatDayMonthShort, formatEpisodeCode, formatWeekdayShort, localDateKey } from '@/lib/format';
import { borderWidths, colors, dimensions, spacing } from '@/theme/tokens';

/** Upcoming episodes of the tracked series, one row per episode with its date first. */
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
        skeleton="rows"
        loadingLabel="Carregando próximos episódios"
        error={failed ? { message: 'Não deu para carregar os próximos episódios. Tente de novo.', onRetry: retry } : null}
        empty={visibleEpisodes.length === 0 ? {
          title: episodes.length === 0 ? 'Nenhum episódio com data marcada' : 'Nenhum episódio neste filtro',
          description: episodes.length === 0
            ? 'Quando uma série que você acompanha anunciar a data do próximo episódio, ele aparece aqui.'
            : 'Troque o filtro para ver os outros episódios.',
        } : null}
      >
        <View>
          {visibleEpisodes.map((episode) => (
            <CalendarRow
              key={episode.episodeId}
              episode={episode}
              title={titleBySeries.get(episode.series.seriesId)?.title ?? 'Série acompanhada'}
            />
          ))}
        </View>
      </SectionState>
    </View>
  );
}

function CalendarRow({ episode, title }: { episode: CalendarEpisode; title: string }) {
  const router = useRouter();
  const date = new Date(`${episode.releaseDate}T12:00:00`);
  const today = localDateKey(new Date()) === episode.releaseDate;
  const kind = episode.episodeNumber === 1 ? 'Estreia' : episode.episodeNumber === episode.lastEpisodeNumber ? 'Final' : null;
  const code = formatEpisodeCode(episode.seasonNumber, episode.episodeNumber);
  const when = today ? 'Hoje' : `${formatWeekdayShort(date)} ${formatDayMonthShort(date)}`;

  return (
    <Pressable
      accessibilityRole="link"
      accessibilityLabel={`${when}: ${title}, ${code}${kind ? `, ${kind.toLowerCase()} da temporada` : ''}`}
      onPress={() => {
        if (episode.series.provider && episode.series.externalId) {
          router.push(`/title/${episode.series.provider}/series/${encodeURIComponent(episode.series.externalId)}`);
        }
      }}
      style={({ pressed }) => [styles.row, pressed && styles.pressed]}
    >
      <View style={styles.date}>
        <Text variant="caption" tone={today ? 'brand' : 'secondary'} weight="semiBold" numeric>
          {today ? 'Hoje' : formatWeekdayShort(date)}
        </Text>
        <Text variant="bodySmall" weight="semiBold" numeric>
          {formatDayMonthShort(date)}
        </Text>
      </View>
      <View style={styles.copy}>
        <Text variant="body" weight="semiBold" numberOfLines={1}>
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
  row: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: spacing.medium,
    minHeight: dimensions.comfortableTouchTarget + spacing.medium,
    borderBottomWidth: borderWidths.thin,
    borderBottomColor: colors.border,
  },
  date: { width: dimensions.rowPosterWidth },
  copy: { flex: 1, gap: spacing.extraSmall / 2 },
  pressed: { backgroundColor: colors.surface },
});
