import { Pressable, StyleSheet, Text, View } from 'react-native';

import { borderWidths, colors, dimensions, fontFamily, radii, spacing, typography } from '@/theme/tokens';

type Props = {
  selected: boolean;
  label: string;
  onPress: () => void;
};

/** Checkbox row used to flag a comment as containing spoilers. */
export function SpoilerToggle({ selected, label, onPress }: Props) {
  return (
    <Pressable
      accessibilityRole="checkbox"
      accessibilityState={{ checked: selected }}
      aria-checked={selected}
      onPress={onPress}
      style={styles.toggle}
    >
      <View style={[styles.checkbox, selected ? styles.checkedBox : null]}>
        {selected ? <Text style={styles.checkmark}>✓</Text> : null}
      </View>
      <Text style={styles.label}>{label}</Text>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  toggle: {
    minHeight: dimensions.minimumTouchTarget,
    flexDirection: 'row',
    alignItems: 'center',
    gap: spacing.small,
  },
  checkbox: {
    width: dimensions.checkboxSize,
    height: dimensions.checkboxSize,
    alignItems: 'center',
    justifyContent: 'center',
    borderWidth: borderWidths.thin,
    borderColor: colors.textSecondary,
    borderRadius: radii.extraSmall,
  },
  checkedBox: {
    borderColor: colors.brand,
    backgroundColor: colors.brand,
  },
  checkmark: {
    color: colors.white,
    fontSize: typography.caption,
    fontFamily: fontFamily.bold,
  },
  label: {
    flex: 1,
    color: colors.textPrimary,
    fontSize: typography.bodySmall,
    fontFamily: fontFamily.regular,
  },
});
