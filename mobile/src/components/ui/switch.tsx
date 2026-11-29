import { Pressable, Switch as NativeSwitch, StyleSheet, View, type StyleProp, type ViewStyle } from 'react-native';

import { Text } from '@/components/ui/text';
import { borderWidths, colors, dimensions, opacities, spacing } from '@/theme/tokens';

type Props = {
  label: string;
  description?: string;
  value: boolean;
  onValueChange: (value: boolean) => void;
  disabled?: boolean;
  accessibilityHint?: string;
  /** Draws a divider under the row (lists of settings). */
  divided?: boolean;
  style?: StyleProp<ViewStyle>;
  testID?: string;
};

/**
 * Labelled on/off row. The whole row is one `switch` element for screen readers (label, description
 * and `checked` state); the native track is hidden from them and toggles the same value.
 */
export function Switch({
  label,
  description,
  value,
  onValueChange,
  disabled = false,
  accessibilityHint,
  divided = true,
  style,
  testID,
}: Props) {
  return (
    <Pressable
      accessibilityRole="switch"
      accessibilityLabel={description ? `${label}. ${description}` : label}
      accessibilityHint={accessibilityHint}
      accessibilityState={{ checked: value, disabled }}
      disabled={disabled}
      onPress={() => onValueChange(!value)}
      testID={testID}
      style={({ pressed }) => [
        styles.row,
        divided ? styles.divided : null,
        pressed ? styles.pressed : null,
        disabled ? styles.disabled : null,
        style,
      ]}
    >
      <View style={styles.copy}>
        <Text variant="label">{label}</Text>
        {description ? (
          <Text variant="caption" tone="secondary">
            {description}
          </Text>
        ) : null}
      </View>
      <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
        <NativeSwitch
          disabled={disabled}
          onValueChange={onValueChange}
          thumbColor={colors.white}
          trackColor={{ false: colors.surfaceElevated, true: colors.brand }}
          value={value}
        />
      </View>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  row: {
    minHeight: dimensions.minimumTouchTarget,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    gap: spacing.medium,
    paddingVertical: spacing.small,
  },
  divided: {
    minHeight: dimensions.toggleRowMinHeight,
    borderBottomWidth: borderWidths.thin,
    borderBottomColor: colors.border,
  },
  copy: { flex: 1, minWidth: 0, gap: spacing.extraSmall },
  pressed: { opacity: opacities.pressed },
  disabled: { opacity: opacities.disabled },
});
