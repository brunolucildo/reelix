import { StyleSheet } from 'react-native';

import { borderWidths, colors, fontFamily, lineHeights, spacing, typography } from '@/theme/tokens';

/** Section and text styles shared by the blocks of the gamification screen. */
export const gamificationStyles = StyleSheet.create({
  section: {
    gap: spacing.medium,
    paddingTop: spacing.large,
    borderTopWidth: borderWidths.thin,
    borderTopColor: colors.border,
  },
  sectionTitle: {
    color: colors.textPrimary,
    fontSize: typography.section,
    fontFamily: fontFamily.bold,
  },
  body: {
    color: colors.textSecondary,
    fontSize: typography.bodySmall,
    lineHeight: lineHeights.body,
    fontFamily: fontFamily.regular,
  },
  caption: {
    color: colors.textSecondary,
    fontSize: typography.caption,
    lineHeight: lineHeights.caption,
    fontFamily: fontFamily.regular,
  },
});
