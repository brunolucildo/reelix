import { StyleSheet } from 'react-native';

import { colors, dimensions, fontFamily, letterSpacings, lineHeights, opacities, radii, spacing, typography } from '@/theme/tokens';

/** Text, layout and button styles shared by the steps of the onboarding wizard. */
export const onboardingStyles = StyleSheet.create({
  section: {
    gap: spacing.medium,
    paddingTop: spacing.medium,
  },
  eyebrow: {
    color: colors.brandSecondary,
    fontSize: typography.eyebrow,
    fontFamily: fontFamily.extraBold,
    letterSpacing: letterSpacings.wide,
  },
  title: {
    color: colors.textPrimary,
    fontSize: typography.title,
    lineHeight: lineHeights.title,
    fontFamily: fontFamily.extraBold,
  },
  secondaryText: {
    color: colors.textSecondary,
    fontSize: typography.bodySmall,
    lineHeight: lineHeights.body,
    fontFamily: fontFamily.regular,
  },
  selectedCount: {
    color: colors.textSecondary,
    fontSize: typography.caption,
    fontFamily: fontFamily.medium,
  },
  emptyText: {
    color: colors.textSecondary,
    fontSize: typography.bodySmall,
    fontFamily: fontFamily.regular,
  },
  skipButton: {
    minHeight: dimensions.minimumTouchTarget,
    alignItems: 'center',
    justifyContent: 'center',
    paddingHorizontal: spacing.small,
  },
  skipLabel: {
    color: colors.textSecondary,
    fontSize: typography.bodySmall,
    fontFamily: fontFamily.semiBold,
  },
  pressed: {
    opacity: opacities.pressed,
  },
  rule: {
    width: dimensions.accentBarWidth,
    height: dimensions.accentBarHeight,
    marginTop: spacing.medium,
    borderRadius: radii.pill,
    backgroundColor: colors.brand,
  },
});
