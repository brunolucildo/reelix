import { ActivityIndicator, StyleSheet, View, type StyleProp, type ViewStyle } from 'react-native';

import { Text } from '@/components/ui/text';
import { colors, spacing } from '@/theme/tokens';

type Props = {
  label: string;
  /** `inline` sits inside a section; `fullscreen` fills and centers on the screen background. */
  variant?: 'inline' | 'fullscreen';
  /** Hides the visible text (the spinner keeps the label for screen readers). */
  hideLabel?: boolean;
  style?: StyleProp<ViewStyle>;
  testID?: string;
};

/** Spinner with a message, announced politely. API errors still go to the toast, not here. */
export function LoadingState({ label, variant = 'inline', hideLabel = false, style, testID }: Props) {
  const fullscreen = variant === 'fullscreen';
  return (
    <View
      accessibilityLiveRegion="polite"
      testID={testID}
      style={[styles.base, fullscreen ? styles.fullscreen : styles.inline, style]}
    >
      <ActivityIndicator accessibilityLabel={label} color={colors.brand} size={fullscreen ? 'large' : 'small'} />
      {hideLabel ? null : (
        <Text tone="secondary" align="center">
          {label}
        </Text>
      )}
    </View>
  );
}

const styles = StyleSheet.create({
  base: { alignItems: 'center', justifyContent: 'center', gap: spacing.small },
  inline: { padding: spacing.medium },
  fullscreen: { flex: 1, padding: spacing.large, backgroundColor: colors.background },
});
