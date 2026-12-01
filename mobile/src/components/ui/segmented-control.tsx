import { useEffect, useRef, useState, type ComponentRef } from 'react';
import {
  Pressable,
  ScrollView,
  StyleSheet,
  View,
  type LayoutChangeEvent,
  type NativeScrollEvent,
  type NativeSyntheticEvent,
  type StyleProp,
  type ViewStyle,
} from 'react-native';

import { Badge } from '@/components/ui/badge';
import { Icon, type IconName } from '@/components/ui/icon';
import { Text } from '@/components/ui/text';
import { useReducedMotion } from '@/lib/use-reduced-motion';
import { borderWidths, colors, dimensions, focusRing, opacities, radii, spacing } from '@/theme/tokens';

export type SegmentOption<TValue extends string | number> = {
  value: TValue;
  label: string;
  icon?: IconName;
  /** Spoken label when the visible one is not enough (e.g. it includes a count). */
  accessibilityLabel?: string;
  /** Count shown as a `Badge` over the icon. */
  badge?: { count: number; plus?: boolean };
};

type Props<TValue extends string | number> = {
  options: readonly SegmentOption<TValue>[];
  value: TValue;
  onChange: (value: TValue) => void;
  /**
   * `tabs` switches sections of a screen (`tablist`/`tab`); `radio` picks one value of a form
   * (`radiogroup`/`radio`).
   */
  kind?: 'tabs' | 'radio';
  /**
   * `pill`: rounded chips, filled with `brand` when selected. `segment`: equal-width blocks with a
   * `brand` outline. `underline`: icon and label over a `brand` bar.
   */
  appearance?: 'pill' | 'segment' | 'underline';
  /**
   * Scrolls horizontally instead of wrapping when the options do not fit; the selected option is
   * always scrolled fully into view (spec 0033, R5/R6).
   */
  scrollable?: boolean;
  /** Options share the width equally (default for `segment` and `underline`). */
  stretch?: boolean;
  accessibilityLabel?: string;
  style?: StyleProp<ViewStyle>;
  testID?: string;
};

type Span = { x: number; width: number };

/**
 * The horizontal offset that brings `item` fully into a viewport of `viewportWidth` scrolled to
 * `scrollX`, keeping `margin` around it; null when it is already fully visible.
 */
export function offsetToReveal(item: Span, viewportWidth: number, scrollX: number, margin: number): number | null {
  if (item.x < scrollX) return Math.max(0, item.x - margin);
  if (item.x + item.width > scrollX + viewportWidth) return item.x + item.width - viewportWidth + margin;
  return null;
}

/** Single choice among a few options; the selected one is marked by state and shape, not only color. */
export function SegmentedControl<TValue extends string | number>({
  options,
  value,
  onChange,
  kind = 'tabs',
  appearance = 'pill',
  scrollable = false,
  stretch = appearance !== 'pill',
  accessibilityLabel,
  style,
  testID,
}: Props<TValue>) {
  const { scrollRef, onSegmentLayout, onViewportLayout, onScroll } = useRevealSelected(value, scrollable);
  const items = options.map((option) => (
    <Segment
      key={String(option.value)}
      option={option}
      kind={kind}
      appearance={appearance}
      stretch={stretch}
      selected={option.value === value}
      onPress={() => onChange(option.value)}
      onLayout={scrollable ? (event) => onSegmentLayout(option.value, event) : undefined}
    />
  ));
  const role = kind === 'tabs' ? 'tablist' : 'radiogroup';

  if (scrollable) {
    return (
      <ScrollView
        ref={scrollRef}
        horizontal
        onLayout={onViewportLayout}
        onScroll={onScroll}
        scrollEventThrottle={16}
        accessibilityRole={role}
        accessibilityLabel={accessibilityLabel}
        showsHorizontalScrollIndicator={false}
        contentContainerStyle={styles.scrollContent}
        testID={testID}
        style={style}
      >
        {items}
      </ScrollView>
    );
  }

  return (
    <View
      accessibilityRole={role}
      accessibilityLabel={accessibilityLabel}
      testID={testID}
      style={[styles.row, appearance === 'underline' ? styles.underlineRow : null, stretch ? null : styles.wrap, style]}
    >
      {items}
    </View>
  );
}

/**
 * Keeps the selected option of a scrollable control fully visible: it scrolls when the value changes
 * (animated unless the user asked for reduced motion) and starts positioned on it.
 */
function useRevealSelected<TValue extends string | number>(value: TValue, enabled: boolean) {
  const reducedMotion = useReducedMotion();
  const scrollRef = useRef<ComponentRef<typeof ScrollView>>(null);
  const spans = useRef(new Map<TValue, Span>());
  const viewportWidth = useRef(0);
  const scrollX = useRef(0);
  const positioned = useRef(false);
  const [layoutVersion, setLayoutVersion] = useState(0);

  // A new value scrolls with animation; the first layout positions without it.
  useEffect(() => {
    const span = spans.current.get(value);
    if (!enabled || !span || viewportWidth.current === 0) return;
    const animated = positioned.current && !reducedMotion;
    positioned.current = true;
    const offset = offsetToReveal(span, viewportWidth.current, scrollX.current, spacing.medium);
    if (offset === null) return;
    scrollX.current = offset;
    scrollRef.current?.scrollTo({ x: offset, animated });
  }, [enabled, value, layoutVersion, reducedMotion]);

  return {
    scrollRef,
    onSegmentLayout: (option: TValue, event: LayoutChangeEvent) => {
      const { x, width } = event.nativeEvent.layout;
      spans.current.set(option, { x, width });
      if (option === value && !positioned.current) setLayoutVersion((version) => version + 1);
    },
    onViewportLayout: (event: LayoutChangeEvent) => {
      viewportWidth.current = event.nativeEvent.layout.width;
      if (!positioned.current) setLayoutVersion((version) => version + 1);
    },
    onScroll: (event: NativeSyntheticEvent<NativeScrollEvent>) => {
      scrollX.current = event.nativeEvent.contentOffset.x;
    },
  };
}

function Segment<TValue extends string | number>({
  option,
  kind,
  appearance,
  stretch,
  selected,
  onPress,
  onLayout,
}: {
  option: SegmentOption<TValue>;
  kind: 'tabs' | 'radio';
  appearance: 'pill' | 'segment' | 'underline';
  stretch: boolean;
  selected: boolean;
  onPress: () => void;
  onLayout?: (event: LayoutChangeEvent) => void;
}) {
  const [focused, setFocused] = useState(false);
  const tone =
    appearance === 'pill' ? (selected ? 'onBrand' : 'secondary') : appearance === 'underline' && selected ? 'accent' : selected ? 'primary' : 'secondary';

  return (
    <Pressable
      accessibilityRole={kind === 'tabs' ? 'tab' : 'radio'}
      accessibilityLabel={option.accessibilityLabel ?? option.label}
      accessibilityState={kind === 'tabs' ? { selected } : { checked: selected }}
      aria-checked={kind === 'radio' ? selected : undefined}
      onPress={onPress}
      onLayout={onLayout}
      onFocus={() => setFocused(true)}
      onBlur={() => setFocused(false)}
      style={({ pressed }) => [
        styles.segment,
        appearanceStyles[appearance],
        selected ? selectedStyles[appearance] : null,
        stretch ? styles.stretch : null,
        focused ? styles.focused : null,
        pressed ? styles.pressed : null,
      ]}
    >
      {option.icon ? (
        <View>
          <Icon name={option.icon} tone={selected ? 'neutral' : 'muted'} />
          {option.badge ? <Badge count={option.badge.count} plus={option.badge.plus} style={styles.badge} /> : null}
        </View>
      ) : null}
      <Text
        variant={appearance === 'underline' && option.icon ? 'caption' : 'label'}
        weight={selected ? 'bold' : 'semiBold'}
        tone={tone}
        align="center"
        numberOfLines={1}
      >
        {option.label}
      </Text>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', gap: spacing.small },
  wrap: { flexWrap: 'wrap' },
  underlineRow: { gap: 0, borderBottomWidth: borderWidths.thin, borderBottomColor: colors.border },
  scrollContent: { gap: spacing.small, paddingEnd: spacing.medium },
  segment: {
    minHeight: dimensions.minimumTouchTarget,
    minWidth: dimensions.minimumTouchTarget,
    alignItems: 'center',
    justifyContent: 'center',
    gap: spacing.extraSmall,
    paddingHorizontal: spacing.medium,
  },
  stretch: { flex: 1, minWidth: 0, paddingHorizontal: spacing.small },
  focused: { borderColor: focusRing.color, borderWidth: focusRing.width },
  pressed: { opacity: opacities.pressed },
  badge: { position: 'absolute', top: -spacing.small, right: -spacing.medium },
});

const appearanceStyles = StyleSheet.create({
  pill: { borderRadius: radii.pill, backgroundColor: colors.surface, borderWidth: borderWidths.thin, borderColor: colors.border },
  segment: {
    minHeight: dimensions.comfortableTouchTarget,
    borderRadius: radii.small,
    backgroundColor: colors.surface,
    borderWidth: borderWidths.thin,
    borderColor: colors.border,
  },
  underline: {
    paddingVertical: spacing.small,
    borderBottomWidth: borderWidths.thick,
    borderBottomColor: colors.backgroundTransparent,
  },
});

const selectedStyles = StyleSheet.create({
  pill: { backgroundColor: colors.brand, borderColor: colors.brand },
  segment: { backgroundColor: colors.brandSurface, borderColor: colors.brand },
  underline: { borderBottomColor: colors.brand },
});
