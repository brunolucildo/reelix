import { StyleSheet, View, type StyleProp, type ViewStyle } from 'react-native';

import { Text } from '@/components/ui/text';
import { colors, dimensions, radii, spacing } from '@/theme/tokens';

type Props = {
  /** Counts above 99 render as "99+"; `plus` appends "+" when the total is only a lower bound. */
  count: number;
  plus?: boolean;
  tone?: 'brand' | 'neutral';
  /**
   * Hidden from screen readers by default: the control it decorates must say the count in its own
   * label. Pass a label only when the badge stands alone.
   */
  accessibilityLabel?: string;
  style?: StyleProp<ViewStyle>;
  testID?: string;
};

export function formatBadgeCount(count: number, plus = false) {
  return count > 99 ? '99+' : `${count}${plus ? '+' : ''}`;
}

export function Badge({ count, plus = false, tone = 'brand', accessibilityLabel, style, testID }: Props) {
  if (count <= 0) return null;
  const standalone = Boolean(accessibilityLabel);
  return (
    <View
      accessible={standalone}
      accessibilityLabel={accessibilityLabel}
      accessibilityElementsHidden={!standalone}
      importantForAccessibility={standalone ? 'yes' : 'no-hide-descendants'}
      testID={testID}
      style={[styles.badge, tone === 'brand' ? styles.brand : styles.neutral, style]}
    >
      <Text variant="caption" weight="bold" tone={tone === 'brand' ? 'onBrand' : 'primary'} numeric style={styles.label}>
        {formatBadgeCount(count, plus)}
      </Text>
    </View>
  );
}

const styles = StyleSheet.create({
  badge: {
    minWidth: dimensions.badgeSize,
    height: dimensions.badgeSize,
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: radii.pill,
    paddingHorizontal: spacing.extraSmall,
  },
  brand: { backgroundColor: colors.brand },
  neutral: { backgroundColor: colors.surfaceElevated },
  label: { lineHeight: dimensions.badgeSize },
});
