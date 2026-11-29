import { useRouter } from 'expo-router';
import { Pressable, StyleSheet, Text, View } from 'react-native';

import { Button, Poster } from '@/components/ui';
import type { CatalogTitle } from '@/features/catalog/api/catalog-api';
import type { TrackingHistoryEntry } from '@/features/tracking/api/tracking-api';
import { trackingStyles as shared } from '@/features/tracking/components/tracking-styles';
import { WatchedAtEditor } from '@/features/tracking/components/watched-at-editor';
import { formatDateTimeMedium } from '@/lib/format';
import { dimensions, spacing } from '@/theme/tokens';

type Props = {
  entry: TrackingHistoryEntry;
  title: CatalogTitle | undefined;
  isEditing: boolean;
  isSaving: boolean;
  onEdit: () => void;
  onCancelEdit: () => void;
  onSubmitWatchedAt: (watchedAtIso: string) => string | null;
  onRemove: () => void;
};

export function WatchHistoryEntry({
  entry,
  title,
  isEditing,
  isSaving,
  onEdit,
  onCancelEdit,
  onSubmitWatchedAt,
  onRemove,
}: Props) {
  const router = useRouter();
  const watchedAtLabel = formatDateTimeMedium(new Date(entry.watchedAt));

  return (
    <View style={shared.card}>
      {title ? (
        <Pressable
          accessibilityRole="link"
          accessibilityLabel={`${title.title}, visto em ${watchedAtLabel}`}
          onPress={() => router.push(
            `/title/${title.provider}/${title.contentType}/${encodeURIComponent(title.externalId)}`,
          )}
          style={styles.title}
        >
          <Poster uri={title.posterUrl} title={title.title} size="row" decorative />
          <View style={styles.titleCopy}>
            <Text style={shared.cardTitle}>{title.title}</Text>
            <Text style={shared.description}>
              {entry.type === 'movie' ? 'Filme' : 'Episódio de série'}
              {title.releaseDate ? `, ${title.releaseDate.slice(0, 4)}` : ''}
            </Text>
          </View>
        </Pressable>
      ) : (
        <Text style={shared.cardTitle}>
          {entry.type === 'movie' ? 'Filme assistido' : 'Episódio assistido'}
        </Text>
      )}
      <Text style={shared.description}>{watchedAtLabel}</Text>
      {isEditing ? (
        <WatchedAtEditor
          watchedAt={entry.watchedAt}
          disabled={isSaving}
          onSubmit={onSubmitWatchedAt}
          onCancel={onCancelEdit}
        />
      ) : (
        <View style={styles.actions}>
          <Button
            label="Corrigir data"
            variant="secondary"
            size="sm"
            accessibilityLabel={`Corrigir data e hora de ${title?.title ?? 'este registro'}`}
            disabled={isSaving}
            onPress={onEdit}
          />
          {entry.type === 'movie' || entry.seriesId ? (
            <Button
              label="Desmarcar"
              variant="quiet"
              size="sm"
              accessibilityLabel={`Desmarcar ${entry.type === 'movie' ? 'filme' : 'episódio'} assistido em ${watchedAtLabel}`}
              disabled={isSaving}
              onPress={onRemove}
            />
          ) : null}
        </View>
      )}
    </View>
  );
}

const styles = StyleSheet.create({
  title: {
    minHeight: dimensions.rowPosterHeight,
    flexDirection: 'row',
    alignItems: 'center',
    gap: spacing.medium,
  },
  titleCopy: { flex: 1, gap: spacing.extraSmall },
  actions: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: spacing.small,
  },
});
