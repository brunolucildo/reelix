import { StyleSheet, View, type StyleProp, type ViewStyle } from 'react-native';

import { Text } from '@/components/ui/text';
import { colors, dimensions, radii, spacing } from '@/theme/tokens';

type Props = {
  watched: number;
  total: number;
  /** What the strip counts, read before the numbers (e.g. "Temporada 2 de Ruptura"). */
  label: string;
  /** Show "8 de 10" next to the strip (default) — the state never depends on color alone. */
  showCount?: boolean;
  style?: StyleProp<ViewStyle>;
  testID?: string;
};

/**
 * Episode progress drawn as the film strip of the Reelix "R": one frame per episode, watched
 * frames in the brand color. Seasons longer than `filmStripMaxFrames` are drawn
 * proportionally. The one memorable element of the visual language (spec 0020 plan §6).
 */
export function FilmStripProgress({ watched, total, label, showCount = true, style, testID }: Props) {
  const safeTotal = Math.max(0, total);
  const safeWatched = Math.min(Math.max(0, watched), safeTotal);
  const frames = Math.min(safeTotal, dimensions.filmStripMaxFrames);
  const filled = safeTotal === 0 ? 0 : Math.round((safeWatched / safeTotal) * frames);
  const count = `${safeWatched} de ${safeTotal}`;
  return (
    <View
      accessibilityRole="progressbar"
      accessibilityLabel={label}
      accessibilityValue={{ min: 0, max: safeTotal, now: safeWatched, text: `${count} episódios` }}
      testID={testID}
      style={[styles.container, style]}
    >
      <View style={styles.strip}>
        {Array.from({ length: frames }, (_, index) => (
          <View key={index} style={[styles.frame, index < filled ? styles.watched : styles.pending]} />
        ))}
      </View>
      {showCount ? (
        <Text variant="caption" tone="secondary" numeric>
          {count}
        </Text>
      ) : null}
    </View>
  );
}

const styles = StyleSheet.create({
  container: { flexDirection: 'row', alignItems: 'center', gap: spacing.small },
  strip: { flex: 1, flexDirection: 'row', gap: spacing.extraSmall / 2 },
  frame: { flex: 1, height: dimensions.filmStripFrameHeight, borderRadius: radii.extraSmall / 2 },
  watched: { backgroundColor: colors.brand },
  pending: { backgroundColor: colors.brandSurface },
});
