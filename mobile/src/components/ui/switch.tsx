import { Platform, Pressable, Switch as NativeSwitch, StyleSheet, View, type StyleProp, type ViewStyle } from 'react-native';

import { Text } from '@/components/ui/text';
import { borderWidths, colors, dimensions, opacities, radii, spacing } from '@/theme/tokens';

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
 * and `checked` state). On Android and iOS the platform switch draws the track, hidden from screen
 * readers; on web the row draws its own track, because React Native Web's switch is a focusable
 * `<input>` without a name nested inside the row (spec 0024, R4).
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
      aria-checked={value}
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
      {Platform.OS === 'web' ? (
        <View style={[styles.track, value ? styles.trackOn : null]}>
          <View style={styles.thumb} />
        </View>
      ) : (
        <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
          <NativeSwitch
            disabled={disabled}
            onValueChange={onValueChange}
            thumbColor={colors.white}
            trackColor={{ false: colors.surfaceElevated, true: colors.brand }}
            value={value}
          />
        </View>
      )}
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
  track: {
    width: dimensions.switchTrackWidth,
    height: dimensions.switchTrackHeight,
    justifyContent: 'center',
    alignItems: 'flex-start',
    paddingHorizontal: (dimensions.switchTrackHeight - dimensions.switchThumbSize) / 2,
    borderRadius: radii.pill,
    backgroundColor: colors.surfaceElevated,
  },
  trackOn: { alignItems: 'flex-end', backgroundColor: colors.brand },
  thumb: {
    width: dimensions.switchThumbSize,
    height: dimensions.switchThumbSize,
    borderRadius: radii.pill,
    backgroundColor: colors.white,
  },
  pressed: { opacity: opacities.pressed },
  disabled: { opacity: opacities.disabled },
});
