import { StyleSheet, View, type StyleProp, type ViewStyle } from 'react-native';

import { colors, dimensions, radii } from '@/theme/tokens';

type Props = {
  /** Progress from 0 to 1. */
  value: number;
  /** What the bar measures, read with the percentage (e.g. "Progresso da conquista Cinéfilo"). */
  label: string;
  style?: StyleProp<ViewStyle>;
  testID?: string;
};

/** A thin progress bar for anything that is not a run of episodes (see `FilmStripProgress`). */
export function ProgressBar({ value, label, style, testID }: Props) {
  const clamped = Math.min(1, Math.max(0, value));
  const percent = Math.round(clamped * 100);
  return (
    <View
      accessibilityRole="progressbar"
      accessibilityLabel={label}
      accessibilityValue={{ min: 0, max: 100, now: percent, text: `${percent}%` }}
      testID={testID}
      style={[styles.track, style]}
    >
      <View style={[styles.fill, { width: `${percent}%` }]} />
    </View>
  );
}

const styles = StyleSheet.create({
  track: { height: dimensions.progressBarHeight, borderRadius: radii.pill, backgroundColor: colors.brandSurface, overflow: 'hidden' },
  fill: { height: '100%', borderRadius: radii.pill, backgroundColor: colors.brand },
});
