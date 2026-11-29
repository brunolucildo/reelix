import { StyleSheet } from 'react-native';

import { colors, fontFamily, lineHeights, spacing, typography } from '@/theme/tokens';

/** Text, layout and button styles shared by the steps of the onboarding wizard. */
export const onboardingStyles = StyleSheet.create({
  section: {
    gap: spacing.medium,
    paddingTop: spacing.medium,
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
});
