import { useEffect } from 'react';
import { StyleSheet, type DimensionValue, type StyleProp, type ViewStyle } from 'react-native';
import Reanimated, {
  Easing,
  cancelAnimation,
  useAnimatedStyle,
  useSharedValue,
  withRepeat,
  withTiming,
} from 'react-native-reanimated';

import { useReducedMotion } from '@/lib/use-reduced-motion';
import { colors, motion, opacities, radii } from '@/theme/tokens';

type Props = {
  width?: DimensionValue;
  height: DimensionValue;
  radius?: keyof typeof radii;
  style?: StyleProp<ViewStyle>;
  testID?: string;
};

const [x1, y1, x2, y2] = motion.easing.standard;
const PULSE_REPEAT_FOREVER = -1;

/**
 * Placeholder block with an opacity pulse while content loads. Decorative: the surrounding
 * `LoadingState` (or the screen) announces the loading. Static when reduce motion is on.
 */
export function Skeleton({ width = '100%', height, radius = 'small', style, testID }: Props) {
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
    <Reanimated.View
      accessibilityElementsHidden
      importantForAccessibility="no-hide-descendants"
      testID={testID}
      style={[styles.block, { width, height, borderRadius: radii[radius] }, animatedStyle, style]}
    />
  );
}

const styles = StyleSheet.create({
  block: { backgroundColor: colors.surfaceElevated },
});
