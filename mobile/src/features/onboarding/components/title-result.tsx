import { Pressable, StyleSheet, View } from 'react-native';

import { Icon, Poster, Text } from '@/components/ui';
import type { CatalogTitle } from '@/features/catalog/api/catalog-api';
import { borderWidths, colors, dimensions, opacities, spacing } from '@/theme/tokens';

type Props = {
  title: CatalogTitle;
  selected: boolean;
  onPress: () => void;
};

/** Search result row of the favorites steps (checkbox semantics); the state is said in words. */
export function TitleResult({ title, selected, onPress }: Props) {
  const year = title.releaseDate?.slice(0, 4);
  return (
    <Pressable
      accessibilityRole="checkbox"
      accessibilityLabel={year ? `${title.title}, ${year}` : title.title}
      accessibilityState={{ checked: selected }}
      aria-checked={selected}
      onPress={onPress}
      style={({ pressed }) => [styles.row, pressed ? styles.pressed : null]}
    >
      <Poster uri={title.posterUrl} title={title.title} size="thumbnail" decorative />
      <View style={styles.info}>
        <Text variant="bodySmall" weight="semiBold" numberOfLines={2}>{title.title}</Text>
        {year ? <Text variant="caption" tone="secondary" numeric>{year}</Text> : null}
      </View>
      <View style={styles.mark}>
        {selected ? <Icon name="check" size="small" /> : null}
        <Text variant="caption" weight="semiBold" tone={selected ? 'primary' : 'secondary'}>
          {selected ? 'Escolhido' : 'Escolher'}
        </Text>
      </View>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  row: {
    minHeight: dimensions.minimumTouchTarget,
    flexDirection: 'row',
    alignItems: 'center',
    gap: spacing.medium,
    paddingVertical: spacing.small,
    borderBottomWidth: borderWidths.thin,
    borderBottomColor: colors.border,
  },
  pressed: { opacity: opacities.pressed },
  info: { flex: 1, gap: spacing.extraSmall },
  mark: { flexDirection: 'row', alignItems: 'center', gap: spacing.extraSmall },
});
