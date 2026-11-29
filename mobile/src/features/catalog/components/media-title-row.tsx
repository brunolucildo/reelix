import { useRouter } from 'expo-router';
import type { ReactNode } from 'react';
import { Pressable, StyleSheet, View } from 'react-native';

import { Poster, Text } from '@/components/ui';
import type { CatalogTitle } from '@/features/catalog/api/catalog-api';
import { borderWidths, colors, spacing } from '@/theme/tokens';

/** "Filme, 2024" — kind and year of a title, read as one line. */
export function describeTitle(title: Pick<CatalogTitle, 'contentType' | 'releaseDate'>) {
  const kind = title.contentType === 'movie' ? 'Filme' : 'Série';
  const year = title.releaseDate?.slice(0, 4);
  return year ? `${kind}, ${year}` : kind;
}

/**
 * A title as a list row: poster, name, kind and year, genres; opens the title detail. Actions
 * for the title (remove, move) come as children below the row. `layout="poster"` is the tall
 * variant for grids.
 */
export function MediaTitleRow({
  title,
  children,
  layout = 'row',
}: {
  title: CatalogTitle;
  children?: ReactNode;
  layout?: 'row' | 'poster';
}) {
  const router = useRouter();
  const meta = describeTitle(title);

  return (
    <View style={[styles.item, layout === 'poster' && styles.posterItem]}>
      <Pressable
        accessibilityRole="link"
        accessibilityLabel={`${title.title}, ${meta}`}
        onPress={() => router.push(`/title/${title.provider}/${title.contentType}/${encodeURIComponent(title.externalId)}`)}
        style={({ pressed }) => [layout === 'poster' ? styles.posterLink : styles.rowLink, pressed && styles.pressed]}
      >
        <Poster uri={title.posterUrl} title={title.title} size={layout === 'poster' ? 'carousel' : 'row'} decorative />
        <View style={styles.copy}>
          <Text variant="body" weight="semiBold" numberOfLines={2}>
            {title.title}
          </Text>
          <Text variant="caption" tone="secondary" numeric>
            {meta}
          </Text>
          {title.genres.length > 0 ? (
            <Text variant="caption" tone="secondary" numberOfLines={1}>
              {title.genres.join(', ')}
            </Text>
          ) : null}
        </View>
      </Pressable>
      {children ? <View style={styles.actions}>{children}</View> : null}
    </View>
  );
}

const styles = StyleSheet.create({
  item: { gap: spacing.small, paddingBottom: spacing.medium, borderBottomWidth: borderWidths.thin, borderBottomColor: colors.border },
  posterItem: { borderBottomWidth: 0 },
  rowLink: { flexDirection: 'row', gap: spacing.medium, alignItems: 'center' },
  posterLink: { gap: spacing.small },
  copy: { flex: 1, gap: spacing.extraSmall / 2 },
  actions: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.small },
  pressed: { backgroundColor: colors.surface },
});
