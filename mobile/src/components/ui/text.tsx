import type { ReactNode } from 'react';
import { StyleSheet, Text as NativeText, type StyleProp, type TextProps as NativeTextProps, type TextStyle } from 'react-native';

import { colors, fontFamily, letterSpacings, lineHeights, textScale, typography } from '@/theme/tokens';

export type TextVariant = 'display' | 'title' | 'section' | 'body' | 'bodySmall' | 'caption' | 'label' | 'eyebrow';
export type TextTone = 'primary' | 'secondary' | 'brand' | 'accent' | 'error' | 'success' | 'warning' | 'onBrand';
export type TextWeight = keyof typeof fontFamily;

type Props = Omit<NativeTextProps, 'style'> & {
  children: ReactNode;
  variant?: TextVariant;
  tone?: TextTone;
  /** Overrides the variant's default family (the weight is the family; never `fontWeight`). */
  weight?: TextWeight;
  /** Tabular figures, for counters, pages and dates that change in place. */
  numeric?: boolean;
  /** Exposes the text as a heading to screen readers. */
  header?: boolean;
  align?: 'auto' | 'left' | 'center' | 'right';
  style?: StyleProp<TextStyle>;
};

const variantStyles = StyleSheet.create({
  display: { fontSize: typography.display, lineHeight: lineHeights.display, fontFamily: fontFamily.extraBold, letterSpacing: letterSpacings.tight },
  title: { fontSize: typography.title, lineHeight: lineHeights.title, fontFamily: fontFamily.extraBold },
  section: { fontSize: typography.section, lineHeight: lineHeights.section, fontFamily: fontFamily.bold },
  body: { fontSize: typography.body, lineHeight: lineHeights.body, fontFamily: fontFamily.regular },
  bodySmall: { fontSize: typography.bodySmall, lineHeight: lineHeights.bodySmall, fontFamily: fontFamily.regular },
  caption: { fontSize: typography.caption, lineHeight: lineHeights.caption, fontFamily: fontFamily.regular },
  label: { fontSize: typography.bodySmall, lineHeight: lineHeights.bodySmall, fontFamily: fontFamily.semiBold },
  eyebrow: { fontSize: typography.eyebrow, lineHeight: lineHeights.eyebrow, fontFamily: fontFamily.bold, letterSpacing: letterSpacings.wide, textTransform: 'uppercase' },
});

const toneColors: Record<TextTone, string> = {
  primary: colors.textPrimary,
  secondary: colors.textSecondary,
  brand: colors.brand,
  accent: colors.brandSecondary,
  error: colors.error,
  success: colors.success,
  warning: colors.warning,
  onBrand: colors.onBrand,
};

/** Headings and labels cap the system font scale; body copy scales freely. */
const cappedVariants = new Set<TextVariant>(['display', 'title', 'section', 'label', 'eyebrow']);

/**
 * Typography primitive: size, line height and family come from tokens by `variant`. Long single-line
 * text should pass `numberOfLines` and live in a container with `minWidth: 0` so it can shrink.
 */
export function Text({
  children,
  variant = 'body',
  tone = 'primary',
  weight,
  numeric = false,
  header = false,
  align,
  style,
  maxFontSizeMultiplier,
  accessibilityRole,
  ...rest
}: Props) {
  return (
    <NativeText
      {...rest}
      accessibilityRole={header ? 'header' : accessibilityRole}
      maxFontSizeMultiplier={maxFontSizeMultiplier ?? (cappedVariants.has(variant) ? textScale.maxFontSizeMultiplier : undefined)}
      style={[
        variantStyles[variant],
        { color: toneColors[tone] },
        weight ? { fontFamily: fontFamily[weight] } : null,
        numeric ? styles.numeric : null,
        align ? { textAlign: align } : null,
        style,
      ]}
    >
      {children}
    </NativeText>
  );
}

const styles = StyleSheet.create({
  numeric: { fontVariant: ['tabular-nums'] },
});
