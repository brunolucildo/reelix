import { useState, type ReactNode } from 'react';
import { Pressable, StyleSheet, View, type StyleProp, type ViewStyle } from 'react-native';

import { borderWidths, colors, focusRing, opacities, radii, spacing } from '@/theme/tokens';

type Props = {
  children: ReactNode;
  /** `surface` for content blocks; `elevated` for nested blocks; `form` for the auth form card. */
  variant?: 'surface' | 'elevated' | 'form';
  padding?: 'none' | 'small' | 'medium' | 'large';
  bordered?: boolean;
  /** Makes the whole card a button; pass `accessibilityLabel` when the content is not a good label. */
  onPress?: () => void;
  accessibilityLabel?: string;
  accessibilityHint?: string;
  style?: StyleProp<ViewStyle>;
  testID?: string;
};

const paddings = { none: 0, small: spacing.small, medium: spacing.medium, large: spacing.large } as const;

export function Card({
  children,
  variant = 'surface',
  padding = 'medium',
  bordered = false,
  onPress,
  accessibilityLabel,
  accessibilityHint,
  style,
  testID,
}: Props) {
  const [focused, setFocused] = useState(false);
  const base = [
    styles.card,
    variantStyles[variant],
    { padding: paddings[padding] },
    bordered || variant === 'form' ? styles.bordered : null,
  ];

  if (!onPress) {
    return (
      <View testID={testID} style={[base, style]}>
        {children}
      </View>
    );
  }

  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={accessibilityLabel}
      accessibilityHint={accessibilityHint}
      onPress={onPress}
      onFocus={() => setFocused(true)}
      onBlur={() => setFocused(false)}
      testID={testID}
      style={({ pressed }) => [base, focused ? styles.focused : null, pressed ? styles.pressed : null, style]}
    >
      {children}
    </Pressable>
  );
}

const styles = StyleSheet.create({
  card: { borderRadius: radii.medium },
  bordered: { borderWidth: borderWidths.thin, borderColor: colors.border },
  focused: { borderWidth: focusRing.width, borderColor: focusRing.color },
  pressed: { opacity: opacities.pressed },
});

const variantStyles = StyleSheet.create({
  surface: { backgroundColor: colors.surface },
  elevated: { backgroundColor: colors.surfaceElevated },
  form: { backgroundColor: colors.surface, borderRadius: radii.large },
});
