import { Image } from 'expo-image';
import { useState } from 'react';
import { useRouter } from 'expo-router';
import { Pressable, ScrollView, StyleSheet, Text, View } from 'react-native';

import { EmptyState } from '@/components/ui/empty-state';
import { ErrorState } from '@/components/ui/error-state';
import { LoadingState } from '@/components/ui/loading-state';
import { SegmentedControl } from '@/components/ui/segmented-control';

import {
  type CalendarEpisode,
  type CalendarFilter,
  useUpcomingCalendar,
} from '@/features/home/hooks/use-upcoming-calendar';
import { colors, dimensions, fontFamily, opacities, radii, spacing, typography } from '@/theme/tokens';
import { formatDateMedium, localDateKey } from '@/lib/format';

export function UpcomingCalendarSection() {
  const [filter, setFilter] = useState<CalendarFilter>('all');
  const { episodes, visibleEpisodes, titleBySeries, loading, failed, retry } = useUpcomingCalendar(filter);

  return (
    <View style={styles.section}>
      <Text accessibilityRole="header" style={styles.heading}>Calendário</Text>
      <SegmentedControl
        accessibilityLabel="Filtrar calendário"
        options={[
          { value: 'all', label: 'Todos' },
          { value: 'premiere', label: 'Estreia' },
          { value: 'final', label: 'Final' },
        ]}
        value={filter}
        onChange={setFilter}
      />
      {loading ? (
        <LoadingState label="Buscando próximos episódios..." style={styles.status} />
      ) : failed ? (
        <ErrorState message="Não foi possível carregar o calendário." onRetry={retry} style={styles.status} />
      ) : visibleEpisodes.length === 0 ? (
        <EmptyState
          title={episodes.length === 0 ? 'Nenhum episódio com data confirmada' : 'Nenhum episódio neste filtro'}
          description={episodes.length === 0
            ? 'Não há próximos episódios com data confirmada nas suas séries.'
            : 'Não há episódios para este filtro.'}
        />
      ) : (
        <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={styles.cards}>
          {visibleEpisodes.map((episode) => {
            const title = titleBySeries.get(episode.series.seriesId);
            return (
              <CalendarEpisodeCard
                key={episode.episodeId}
                episode={episode}
                imageUrl={title?.backdropUrl ?? title?.posterUrl ?? null}
                title={title?.title ?? 'Série acompanhada'}
              />
            );
          })}
        </ScrollView>
      )}
    </View>
  );
}

function CalendarEpisodeCard({
  episode,
  imageUrl,
  title,
}: {
  episode: CalendarEpisode;
  imageUrl: string | null;
  title: string;
}) {
  const router = useRouter();
  const date = new Date(`${episode.releaseDate}T12:00:00`);
  const formattedDate = formatDateMedium(date);
  const daysUntil = Math.max(0, Math.ceil(
    (new Date(`${episode.releaseDate}T00:00:00`).getTime() -
      new Date(`${localDateKey(new Date())}T00:00:00`).getTime()) / 86_400_000,
  ));
  const releaseLabel = daysUntil === 0 ? 'Hoje' : daysUntil === 1 ? 'Amanhã' : `Em ${daysUntil} dias`;
  const episodeStatus = episode.episodeNumber === 1
    ? 'Estreia'
    : episode.episodeNumber === episode.lastEpisodeNumber
      ? 'Final'
      : null;

  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={`Abrir ${title}, temporada ${episode.seasonNumber}, episódio ${episode.episodeNumber ?? ''}`}
      onPress={() => {
        if (episode.series.provider && episode.series.externalId) {
          router.push(`/title/${episode.series.provider}/series/${encodeURIComponent(episode.series.externalId)}`);
        }
      }}
      style={({ pressed }) => [styles.episodeCard, pressed && styles.pressed]}
    >
      {imageUrl ? <Image contentFit="cover" source={{ uri: imageUrl }} style={styles.episodeImage} /> : null}
      <View style={styles.episodeCopy}>
        <Text numberOfLines={1} style={styles.episodeSeries}>{title}</Text>
        {episodeStatus ? <Text style={styles.episodeStatus}>{episodeStatus}</Text> : null}
        <Text numberOfLines={1} style={styles.statusText}>
          T{episode.seasonNumber} · E{episode.episodeNumber ?? '?'} · {episode.episodeTitle}
        </Text>
        <Text style={styles.releaseDate}>{formattedDate} · {releaseLabel}</Text>
      </View>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  section: { gap: spacing.medium },
  heading: {
    color: colors.textPrimary,
    fontSize: typography.section,
    fontFamily: fontFamily.bold,
  },
  cards: { gap: spacing.medium, paddingEnd: spacing.medium },
  episodeCard: {
    width: dimensions.posterWidth * 1.65,
    overflow: 'hidden',
    borderRadius: radii.medium,
    backgroundColor: colors.surface,
  },
  episodeImage: {
    width: '100%',
    height: dimensions.posterHeight * 0.6,
    backgroundColor: colors.surfaceElevated,
  },
  episodeCopy: { gap: spacing.extraSmall, padding: spacing.small },
  episodeSeries: {
    color: colors.textPrimary,
    fontSize: typography.body,
    fontFamily: fontFamily.bold,
  },
  releaseDate: {
    color: colors.brandSecondary,
    fontSize: typography.caption,
    fontFamily: fontFamily.semiBold,
  },
  episodeStatus: {
    alignSelf: 'flex-start',
    paddingHorizontal: spacing.small,
    paddingVertical: spacing.extraSmall,
    overflow: 'hidden',
    borderRadius: radii.pill,
    backgroundColor: colors.brandSurface,
    color: colors.brandSecondary,
    fontSize: typography.caption,
    fontFamily: fontFamily.semiBold,
  },
  status: {
    minHeight: dimensions.posterHeight * 0.6,
    alignItems: 'center',
    justifyContent: 'center',
    gap: spacing.small,
    padding: spacing.medium,
    borderRadius: radii.medium,
    backgroundColor: colors.surface,
  },
  statusText: {
    color: colors.textSecondary,
    fontSize: typography.bodySmall,
    fontFamily: fontFamily.regular,
  },
  pressed: { opacity: opacities.pressed },
});
