import { StyleSheet } from 'react-native';

import { borderWidths, colors, fontFamily, spacing, typography } from '@/theme/tokens';

/** Text and card styles shared by the sections of the tracking screen. */
export const trackingStyles = StyleSheet.create({
  section: {
    gap: spacing.medium,
  },
  sectionTitle: {
    color: colors.textPrimary,
    fontFamily: fontFamily.bold,
    fontSize: typography.section,
  },
  description: {
    color: colors.textSecondary,
    fontFamily: fontFamily.regular,
    fontSize: typography.body,
  },
  validation: {
    color: colors.error,
    fontFamily: fontFamily.regular,
    fontSize: typography.body,
  },
  /** A block of the tracking screen: separated by a hairline, never boxed (design plan §2). */
  card: {
    gap: spacing.small,
    paddingVertical: spacing.medium,
    borderBottomWidth: borderWidths.thin,
    borderBottomColor: colors.border,
  },
  cardTitle: {
    color: colors.textPrimary,
    fontFamily: fontFamily.semiBold,
    fontSize: typography.body,
  },
  watchedCount: {
    color: colors.textPrimary,
    fontFamily: fontFamily.medium,
    fontSize: typography.body,
  },
});
