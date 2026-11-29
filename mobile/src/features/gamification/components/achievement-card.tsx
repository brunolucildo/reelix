import { StyleSheet, View } from 'react-native';

import { ProgressBar, Text } from '@/components/ui';
import type { AchievementProgress } from '@/features/gamification/api/gamification-api';
import { AchievementMedal } from '@/features/gamification/components/achievement-medal';
import { formatDate } from '@/lib/format';
import { borderWidths, colors, dimensions, spacing } from '@/theme/tokens';

/** "Conquistada em 12/06/2030", "Bloqueada, 3 de 10" or "Revogada, 8 de 10": the state in words. */
export function describeAchievement(achievement: AchievementProgress) {
  if (achievement.isEarned) {
    return achievement.firstEarnedAt ? `Conquistada em ${formatDate(achievement.firstEarnedAt)}` : 'Conquistada';
  }
  const progress = `${Math.min(achievement.currentValue, achievement.threshold)} de ${achievement.threshold}`;
  return achievement.status === 'revoked' ? `Revogada, ${progress}` : `Bloqueada, ${progress}`;
}

/** One achievement as a row: medal, name, state in words and, while locked, a progress bar. */
export function AchievementCard({ achievement }: { achievement: AchievementProgress }) {
  const progress = Math.min(achievement.currentValue / achievement.threshold, 1);
  return (
    <View style={styles.row}>
      <AchievementMedal
        code={achievement.code}
        title={achievement.title}
        earned={achievement.isEarned}
        size={dimensions.avatarSize}
      />
      <View style={styles.copy}>
        <Text variant="body" weight="semiBold">{achievement.title}</Text>
        <Text variant="bodySmall" tone="secondary">{achievement.description}</Text>
        <Text variant="caption" tone={achievement.isEarned ? 'primary' : 'secondary'} weight="semiBold" numeric>
          {describeAchievement(achievement)}
        </Text>
        {achievement.isEarned ? null : (
          <ProgressBar value={progress} label={`Progresso da conquista ${achievement.title}`} />
        )}
        {achievement.status === 'revoked' ? (
          <Text variant="caption" tone="secondary">Revogada depois de uma mudança no seu histórico.</Text>
        ) : null}
        {achievement.isMetadataIncomplete ? (
          <Text variant="caption" tone="secondary">Pode mudar quando os gêneros de alguns filmes forem conhecidos.</Text>
        ) : null}
      </View>
    </View>
  );
}

const styles = StyleSheet.create({
  row: {
    flexDirection: 'row',
    gap: spacing.medium,
    paddingVertical: spacing.medium,
    borderBottomWidth: borderWidths.thin,
    borderBottomColor: colors.border,
  },
  copy: { flex: 1, gap: spacing.extraSmall },
});
