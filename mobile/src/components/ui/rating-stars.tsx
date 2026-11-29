import { useId } from 'react';
import { Pressable, StyleSheet, View, type AccessibilityActionEvent } from 'react-native';
import Svg, { Defs, LinearGradient, Path, Stop } from 'react-native-svg';

import { formatNumber } from '@/lib/format';
import { colors, dimensions, iconSizes, spacing } from '@/theme/tokens';

const MAX = 5;
const STEP = 0.5;
const STAR = 'M12 2.5l2.9 6.1 6.6.8-4.9 4.6 1.3 6.6L12 17.3l-5.9 3.3 1.3-6.6-4.9-4.6 6.6-.8z';

type Props = {
  /** 0 to 5 in half steps. */
  value: number;
  /** What the stars rate, read first (e.g. "Sua nota", "Média pública"). */
  label: string;
  /** Makes the stars adjustable: a tap sets a whole star, a second tap on it sets the half. */
  onChange?: (value: number) => void;
  size?: 'small' | 'medium';
  disabled?: boolean;
  testID?: string;
};

/** Spoken and visual form of a rating: "4,5 de 5 estrelas". */
export function describeRating(value: number) {
  return `${formatNumber(value, { maximumFractionDigits: 1 })} de ${MAX} estrelas`;
}

function Star({ fill, size }: { fill: 0 | 0.5 | 1; size: number }) {
  const id = useId();
  return (
    <Svg width={size} height={size} viewBox="0 0 24 24">
      <Defs>
        <LinearGradient id={id} x1="0" y1="0" x2="1" y2="0">
          <Stop offset="0.5" stopColor={colors.brand} />
          <Stop offset="0.5" stopColor={colors.brand} stopOpacity={0} />
        </LinearGradient>
      </Defs>
      <Path
        d={STAR}
        fill={fill === 1 ? colors.brand : fill === 0.5 ? `url(#${id})` : 'none'}
        stroke={fill === 0 ? colors.borderStrong : colors.brand}
        strokeWidth={1.5}
        strokeLinejoin="round"
      />
    </Svg>
  );
}

/**
 * Five stars with half steps. Read-only by default; with `onChange` it is one adjustable control
 * (increment/decrement in half stars for screen readers) and each star is a 44 px target.
 */
export function RatingStars({ value, label, onChange, size = 'medium', disabled = false, testID }: Props) {
  const rounded = Math.round(Math.min(MAX, Math.max(0, value)) / STEP) * STEP;
  const starSize = iconSizes[size];
  const fills = Array.from({ length: MAX }, (_, index) => {
    const remaining = rounded - index;
    return (remaining >= 1 ? 1 : remaining >= STEP ? 0.5 : 0) as 0 | 0.5 | 1;
  });
  const description = describeRating(rounded);

  if (!onChange) {
    return (
      <View accessible accessibilityRole="image" accessibilityLabel={`${label}: ${description}`} testID={testID} style={styles.row}>
        {fills.map((fill, index) => <Star key={index} fill={fill} size={starSize} />)}
      </View>
    );
  }

  const adjust = (event: AccessibilityActionEvent) => {
    const next = event.nativeEvent.actionName === 'increment' ? rounded + STEP : rounded - STEP;
    onChange(Math.min(MAX, Math.max(0, next)));
  };

  return (
    <View
      accessible
      accessibilityRole="adjustable"
      accessibilityLabel={label}
      accessibilityValue={{ min: 0, max: MAX, now: rounded, text: description }}
      accessibilityState={{ disabled }}
      accessibilityActions={[{ name: 'increment' }, { name: 'decrement' }]}
      onAccessibilityAction={disabled ? undefined : adjust}
      testID={testID}
      style={styles.row}
    >
      {fills.map((fill, index) => {
        const star = index + 1;
        return (
          <Pressable
            key={star}
            accessible={false}
            disabled={disabled}
            onPress={() => onChange(rounded === star ? star - STEP : star)}
            style={styles.target}
          >
            <Star fill={fill} size={starSize} />
          </Pressable>
        );
      })}
    </View>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.extraSmall },
  target: { minWidth: dimensions.minimumTouchTarget, minHeight: dimensions.minimumTouchTarget, alignItems: 'center', justifyContent: 'center' },
});
