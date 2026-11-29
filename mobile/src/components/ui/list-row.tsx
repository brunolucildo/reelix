import { Platform, Pressable, StyleSheet, View } from 'react-native';

import { Icon } from '@/components/ui/icon';
import { Text } from '@/components/ui/text';
import { borderWidths, colors, dimensions, spacing } from '@/theme/tokens';

type Props = {
  label: string;
  /** A short value on the right (a count, a state); read together with the label. */
  detail?: string;
  onPress: () => void;
  /** `link` when the row navigates (default), `button` when it acts in place. */
  role?: 'link' | 'button';
  testID?: string;
};

/**
 * A full-width navigation row (56 px, label left, detail and chevron right) for lists of
 * destinations such as the Perfil tab. Rows are separated by a hairline, not boxed in cards.
 */
export function ListRow({ label, detail, onPress, role = 'link', testID }: Props) {
  return (
    <Pressable
      accessibilityRole={role}
      // On web the name comes from the visible text, so it always contains it (WCAG 2.5.3, spec 0024
      // R6); native screen readers get the label and the detail joined with a pause.
      accessibilityLabel={Platform.OS === 'web' ? undefined : detail ? `${label}, ${detail}` : label}
      onPress={onPress}
      testID={testID}
      style={({ pressed }) => [styles.row, pressed && styles.pressed]}
    >
      <Text variant="body" weight="medium" style={styles.label}>
        {label}
      </Text>
      {detail ? (
        <Text variant="bodySmall" tone="secondary" numeric>
          {detail}
        </Text>
      ) : null}
      <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
        <Icon name="arrow-down" rotate={270} size="small" tone="muted" />
      </View>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  row: {
    minHeight: dimensions.comfortableTouchTarget + spacing.small,
    flexDirection: 'row',
    alignItems: 'center',
    gap: spacing.small,
    borderBottomWidth: borderWidths.thin,
    borderBottomColor: colors.border,
  },
  pressed: { backgroundColor: colors.surface },
  label: { flex: 1 },
});
