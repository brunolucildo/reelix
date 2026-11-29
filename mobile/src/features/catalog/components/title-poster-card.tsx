import { useRouter } from 'expo-router';
import type { ReactNode } from 'react';
import { Pressable, StyleSheet, View } from 'react-native';

import { Poster, Text } from '@/components/ui';
import type { CatalogTitle } from '@/features/catalog/api/catalog-api';
import { colors, dimensions, spacing } from '@/theme/tokens';

type PosterTitle = Pick<
  CatalogTitle,
  'id' | 'provider' | 'externalId' | 'contentType' | 'title' | 'releaseDate' | 'posterUrl'
> & {
  genres?: string[];
};

/**
 * A title in a carousel: poster, name and year, opening the title detail. Extra lines (an
 * episode to start, a date) come as children. The whole card is one link.
 */
export function TitlePosterCard({
  title,
  children,
  detail,
}: {
  title: PosterTitle;
  children?: ReactNode;
  /** Replaces the year line (e.g. "T1 E1"). */
  detail?: string;
}) {
  const router = useRouter();
  const releaseYear = title.releaseDate?.slice(0, 4);
  const meta = detail ?? releaseYear;

  return (
    <Pressable
      accessibilityRole="link"
      accessibilityLabel={[title.title, meta].filter(Boolean).join(', ')}
      onPress={() => router.push(
        `/title/${title.provider}/${title.contentType}/${encodeURIComponent(title.externalId)}`,
      )}
      style={({ pressed }) => [styles.card, pressed && styles.pressed]}
    >
      <Poster uri={title.posterUrl} title={title.title} decorative />
      <View style={styles.copy}>
        <Text variant="bodySmall" weight="semiBold" numberOfLines={2}>
          {title.title}
        </Text>
        {meta ? (
          <Text variant="caption" tone="secondary" numeric numberOfLines={1}>
            {meta}
          </Text>
        ) : null}
        {children}
      </View>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  card: { width: dimensions.posterWidth, gap: spacing.small },
  copy: { gap: spacing.extraSmall / 2 },
  pressed: { backgroundColor: colors.surface },
});
