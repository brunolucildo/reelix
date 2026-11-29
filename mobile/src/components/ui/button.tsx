import { useState, type ComponentRef, type Ref } from 'react';
import { ActivityIndicator, Pressable, StyleSheet, View, type StyleProp, type ViewStyle } from 'react-native';

import { Icon, type IconName } from '@/components/ui/icon';
import { Text } from '@/components/ui/text';
import { colors, dimensions, focusRing, opacities, radii, spacing } from '@/theme/tokens';

export type ButtonVariant = 'primary' | 'secondary' | 'quiet' | 'destructive';

type Props = {
  label: string;
  onPress: () => void;
  variant?: ButtonVariant;
  /** `md` uses `controlHeight`; `sm` uses `compactControlHeight` (still a 44 px target). */
  size?: 'md' | 'sm';
  loading?: boolean;
  disabled?: boolean;
  icon?: IconName;
  fullWidth?: boolean;
  /** Overrides the spoken label when the visible one is not enough. */
  accessibilityLabel?: string;
  accessibilityHint?: string;
  style?: StyleProp<ViewStyle>;
  testID?: string;
  ref?: Ref<ComponentRef<typeof View>>;
};

/**
 * The app's only button. While `loading` it keeps its label for screen readers, reports `busy`
 * and ignores presses, which prevents double submissions.
 */
export function Button({
  label,
  onPress,
  variant = 'primary',
  size = 'md',
  loading = false,
  disabled = false,
  icon,
  fullWidth = true,
  accessibilityLabel,
  accessibilityHint,
  style,
  testID,
  ref,
}: Props) {
  const [focused, setFocused] = useState(false);
  const isDisabled = disabled || loading;
  const labelTone = variant === 'primary' ? 'onBrand' : variant === 'secondary' ? 'primary' : 'error';

  return (
    <Pressable
      ref={ref}
      accessibilityRole="button"
      accessibilityLabel={accessibilityLabel ?? label}
      accessibilityHint={accessibilityHint}
      accessibilityState={{ busy: loading, disabled: isDisabled }}
      disabled={isDisabled}
      onPress={onPress}
      onFocus={() => setFocused(true)}
      onBlur={() => setFocused(false)}
      testID={testID}
      style={({ pressed }) => [
        styles.button,
        size === 'sm' ? styles.small : styles.medium,
        variantStyles[variant],
        fullWidth ? null : styles.hug,
        focused ? styles.focused : null,
        pressed && !isDisabled ? styles.pressed : null,
        isDisabled ? styles.disabled : null,
        style,
      ]}
    >
      {loading ? (
        <ActivityIndicator color={variant === 'primary' ? colors.onBrand : colors.brandSecondary} />
      ) : (
        <View style={styles.content}>
          {icon ? <Icon name={icon} size="small" /> : null}
          <Text variant={size === 'md' ? 'body' : 'label'} weight={size === 'md' ? 'bold' : 'semiBold'} tone={labelTone} align="center">
            {label}
          </Text>
        </View>
      )}
    </Pressable>
  );
}

const styles = StyleSheet.create({
  button: {
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: radii.medium,
    borderWidth: focusRing.width,
    borderColor: colors.backgroundTransparent,
    paddingHorizontal: spacing.medium,
  },
  medium: { minHeight: dimensions.controlHeight },
  small: { minHeight: dimensions.compactControlHeight, minWidth: dimensions.minimumTouchTarget, paddingHorizontal: spacing.small, borderRadius: radii.small },
  hug: { alignSelf: 'flex-start' },
  content: { flexDirection: 'row', alignItems: 'center', gap: spacing.small },
  focused: { borderColor: focusRing.color },
  pressed: { opacity: opacities.pressed },
  disabled: { opacity: opacities.disabled },
});

const variantStyles = StyleSheet.create({
  primary: { backgroundColor: colors.brand },
  secondary: { backgroundColor: colors.surfaceElevated, borderColor: colors.border },
  quiet: { backgroundColor: colors.backgroundTransparent },
  destructive: { backgroundColor: colors.surfaceElevated, borderColor: colors.error },
});
