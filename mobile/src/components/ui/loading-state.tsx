import { useEffect } from 'react';
import { ActivityIndicator, StyleSheet, View, type StyleProp, type ViewStyle } from 'react-native';
import Reanimated, {
  Easing,
  cancelAnimation,
  useAnimatedStyle,
  useSharedValue,
  withRepeat,
  withTiming,
} from 'react-native-reanimated';

import { BrandMark } from '@/components/ui/brand-mark';
import { Text } from '@/components/ui/text';
import { useReducedMotion } from '@/lib/use-reduced-motion';
import { colors, dimensions, motion, opacities, spacing } from '@/theme/tokens';

type Props = {
  label: string;
  /** `inline` sits inside a section; `fullscreen` fills and centers on the screen background. */
  variant?: 'inline' | 'fullscreen';
  /** Hides the visible text (the label is still read by screen readers). */
  hideLabel?: boolean;
  style?: StyleProp<ViewStyle>;
  testID?: string;
};

/**
 * A wait, announced politely. Inline: a spinner with a message. Full screen: the splash logo,
 * pulsing, so the app opening reads as one piece from the native splash on (spec 0033). API errors
 * still go to the toast, not here.
 */
export function LoadingState({ label, variant = 'inline', hideLabel = false, style, testID }: Props) {
  if (variant === 'fullscreen') {
    return (
      <View
        accessible
        // A named element needs a role on web (aria-label on a bare div is not allowed; spec 0024, R7).
        accessibilityRole="progressbar"
        accessibilityLabel={label}
        accessibilityState={{ busy: true }}
        accessibilityLiveRegion="polite"
        testID={testID}
        style={[styles.base, styles.fullscreen, style]}
      >
        <PulsingLogo />
        {hideLabel ? null : (
          // Below the logo without moving it: the logo stays where the splash drew it.
          <Text tone="secondary" align="center" style={styles.belowLogo}>
            {label}
          </Text>
        )}
      </View>
    );
  }
  return (
    <View accessibilityLiveRegion="polite" testID={testID} style={[styles.base, styles.inline, style]}>
      <ActivityIndicator accessibilityLabel={label} color={colors.brand} size="small" />
      {hideLabel ? null : (
        <Text tone="secondary" align="center">
          {label}
        </Text>
      )}
    </View>
  );
}

const [x1, y1, x2, y2] = motion.easing.standard;
const PULSE_REPEAT_FOREVER = -1;

/** The vertical logo with the `Skeleton` opacity pulse; still when reduce motion is on. */
function PulsingLogo() {
  const reduced = useReducedMotion();
  const opacity = useSharedValue(1);

  useEffect(() => {
    if (reduced) {
      opacity.set(1);
      return;
    }
    opacity.set(
      withRepeat(
        withTiming(opacities.disabled, { duration: motion.duration.pulse, easing: Easing.bezier(x1, y1, x2, y2) }),
        PULSE_REPEAT_FOREVER,
        true,
      ),
    );
    return () => cancelAnimation(opacity);
  }, [opacity, reduced]);

  const animatedStyle = useAnimatedStyle(() => ({ opacity: opacity.get() }));

  return (
    <Reanimated.View style={animatedStyle}>
      <BrandMark variant="vertical" testID="loading-state-logo" />
    </Reanimated.View>
  );
}

const styles = StyleSheet.create({
  base: { alignItems: 'center', justifyContent: 'center', gap: spacing.small },
  inline: { padding: spacing.medium },
  fullscreen: { flex: 1, padding: spacing.large, backgroundColor: colors.background },
  belowLogo: {
    position: 'absolute',
    top: '50%',
    left: spacing.large,
    right: spacing.large,
    marginTop: dimensions.splashLogoHeight / 2 + spacing.medium,
  },
});
