import { StyleSheet } from 'react-native';

import { borderWidths, colors, fontFamily, lineHeights, spacing, typography } from '@/theme/tokens';

/** Styles shared by the cards of the ratings and comments section. */
export const reviewsStyles = StyleSheet.create({
  /** A block of the reviews section: separated by a hairline, never boxed (design plan §2). */
  card: {
    gap: spacing.small,
    paddingTop: spacing.medium,
    borderTopWidth: borderWidths.thin,
    borderTopColor: colors.border,
  },
  subheading: {
    color: colors.textPrimary,
    fontSize: typography.body,
    fontFamily: fontFamily.semiBold,
  },
  secondaryText: {
    color: colors.textSecondary,
    fontSize: typography.bodySmall,
    fontFamily: fontFamily.regular,
    lineHeight: lineHeights.body,
  },
  statusBlock: {
    gap: spacing.small,
  },
});
