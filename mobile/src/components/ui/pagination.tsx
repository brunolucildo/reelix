import { useState } from 'react';
import { Pressable, StyleSheet, View, type StyleProp, type ViewStyle } from 'react-native';

import { Icon } from '@/components/ui/icon';
import { LoadingState } from '@/components/ui/loading-state';
import { Text } from '@/components/ui/text';
import { getTotalPages } from '@/lib/pagination';
import { colors, dimensions, focusRing, opacities, radii, spacing } from '@/theme/tokens';

type Props = {
  page: number;
  pageSize: number;
  totalCount: number;
  onChange: (page: number) => void;
  /** `pages`: "Página 1 de 3" between the arrows. `count`: "Página 1 · 12 registros" above them. */
  variant?: 'pages' | 'count';
  /** Names the list in the accessibility labels ("Página anterior de histórico"). */
  label?: string;
  /** `count` only: plural noun shown after the total. */
  unit?: string;
  /** Disables the arrows and shows "Atualizando..." while a page loads. */
  isFetching?: boolean;
  style?: StyleProp<ViewStyle>;
  testID?: string;
};

/** Previous/next pagination; the arrows are disabled at the ends and the position uses tabular figures. */
export function Pagination({
  page,
  pageSize,
  totalCount,
  onChange,
  variant = 'pages',
  label,
  unit = '',
  isFetching = false,
  style,
  testID,
}: Props) {
  const totalPages = getTotalPages(totalCount, pageSize);
  const previousDisabled = page <= 1 || isFetching;
  const nextDisabled = page >= totalPages || isFetching;
  const suffix = label ? ` de ${label}` : '';

  if (variant === 'pages' && totalPages < 2) return null;
  if (variant === 'count' && totalCount === 0 && page === 1) return null;

  const previous = (
    <ArrowButton
      accessibilityLabel={`Página anterior${suffix}`}
      direction="previous"
      disabled={previousDisabled}
      onPress={() => onChange(Math.max(1, page - 1))}
    />
  );
  const next = (
    <ArrowButton
      accessibilityLabel={`Próxima página${suffix}`}
      direction="next"
      disabled={nextDisabled}
      onPress={() => onChange(Math.min(totalPages, page + 1))}
    />
  );

  if (variant === 'pages') {
    return (
      <View testID={testID} style={[styles.pages, style]}>
        {previous}
        <Text accessibilityLiveRegion="polite" variant="caption" tone="secondary" numeric>
          Página {page} de {totalPages}
        </Text>
        {next}
      </View>
    );
  }

  return (
    <View testID={testID} style={[styles.count, style]}>
      <Text accessibilityLiveRegion="polite" tone="secondary" numeric>
        Página {page} · {totalCount} {unit}
      </Text>
      <View style={styles.controls}>
        {previous}
        {next}
      </View>
      {isFetching ? <LoadingState label="Atualizando..." /> : null}
    </View>
  );
}

function ArrowButton({
  accessibilityLabel,
  direction,
  disabled,
  onPress,
}: {
  accessibilityLabel: string;
  direction: 'previous' | 'next';
  disabled: boolean;
  onPress: () => void;
}) {
  const [focused, setFocused] = useState(false);
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={accessibilityLabel}
      accessibilityState={{ disabled }}
      disabled={disabled}
      onPress={onPress}
      onFocus={() => setFocused(true)}
      onBlur={() => setFocused(false)}
      style={({ pressed }) => [
        styles.arrow,
        focused ? styles.focused : null,
        pressed ? styles.pressed : null,
        disabled ? styles.disabled : null,
      ]}
    >
      <Icon name="arrow-down" rotate={direction === 'previous' ? 90 : 270} />
    </Pressable>
  );
}

const styles = StyleSheet.create({
  pages: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', gap: spacing.small },
  count: { gap: spacing.small },
  controls: { flexDirection: 'row', gap: spacing.small },
  arrow: {
    width: dimensions.minimumTouchTarget,
    height: dimensions.minimumTouchTarget,
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: radii.small,
    borderWidth: focusRing.width,
    borderColor: colors.backgroundTransparent,
    backgroundColor: colors.surfaceElevated,
  },
  focused: { borderColor: focusRing.color },
  pressed: { opacity: opacities.pressed },
  disabled: { opacity: opacities.muted },
});
