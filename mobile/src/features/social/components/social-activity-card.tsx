import { useRouter } from 'expo-router';
import { Pressable, StyleSheet, Text, View } from 'react-native';

import FilmIcon from '@/assets/brand/navigation-icons/films.svg';
import RatingIcon from '@/assets/brand/navigation-icons/rating.svg';
import { useState } from 'react';

import { Button, Poster, Skeleton } from '@/components/ui';
import { ReportDialog } from '@/features/moderation/components/report-dialog';
import { UserAvatar } from '@/components/ui/user-avatar';
import type { SocialActivityData } from '@/features/social/api/social-api';
import { useActivityTitle } from '@/features/social/hooks/use-activity-title';
import { borderWidths, colors, dimensions, fontFamily, lineHeights, opacities, spacing, typography } from '@/theme/tokens';
import { formatActivityTime } from '@/lib/format';

export function SocialActivityCard({ activity, compact = false }: { activity: SocialActivityData; compact?: boolean }) {
  const router = useRouter();
  const [reporting, setReporting] = useState(false);
  const title = useActivityTitle(activity, compact);
  const typeLabel = activity.targetType === 'movie' ? 'Filme' : activity.targetType === 'series' ? 'Série' : 'Episódio';
  const isRating = activity.activityType === 'ratingUpdated';
  const Icon = isRating ? RatingIcon : FilmIcon;
  const openTitle = () => {
    if (activity.targetType === 'episode') return;
    router.push({ pathname: '/title/[provider]/[contentType]/[externalId]', params: { provider: activity.provider, contentType: activity.targetType, externalId: activity.externalId } });
  };

  return <View style={styles.activity}>
    <Pressable accessibilityRole="link" accessibilityLabel={`Ver perfil de ${activity.actorDisplayName}`} onPress={() => router.push({ pathname: '/social-profile/[accountId]', params: { accountId: activity.actorAccountId } })} style={styles.authorRow}>
      <UserAvatar name={activity.actorDisplayName} avatarKey={activity.actorAvatarKey} />
      <View style={styles.copy}>
        <Text style={styles.authorName}>{activity.actorDisplayName}</Text>
        <Text style={styles.secondaryText}>{formatActivityTime(activity.occurredAt)}</Text>
      </View>
      <Icon width={dimensions.iconSize} height={dimensions.iconSize} />
    </Pressable>
    <Text style={styles.action}>{isRating ? 'Compartilhou uma avaliação' : 'Registrou uma visualização'}</Text>
    <Pressable
      accessibilityRole={activity.targetType !== 'episode' ? 'link' : undefined}
      accessibilityLabel={activity.targetType !== 'episode' ? `Abrir ${title.data?.title ?? typeLabel.toLocaleLowerCase('pt-BR')}` : undefined}
      disabled={activity.targetType === 'episode'}
      onPress={openTitle}
      style={({ pressed }) => [styles.publication, pressed && styles.pressed]}
    >
    {compact ? <Text style={styles.secondaryText}>{typeLabel}</Text> : <>
      <Poster uri={title.data?.posterUrl} title={title.data?.title ?? typeLabel} size="row" decorative />
      <View style={styles.copy}>
        <Text style={styles.secondaryText}>{typeLabel}</Text>
        <Text style={styles.title}>{title.data?.title ?? (activity.targetType === 'episode' ? (isRating ? 'Episódio avaliado' : 'Episódio assistido') : 'Atividade compartilhada')}</Text>
        {title.isFetching ? <Skeleton width="60%" height={spacing.medium} /> : null}
      </View>
    </>}
    </Pressable>
    {title.isError ? <Button label="Tentar novamente" onPress={() => void title.refetch()} variant="quiet" /> : null}
    {isRating ? <>
      <Button label="Denunciar avaliação" variant="quiet" size="sm" onPress={() => setReporting(true)} />
      <ReportDialog
        visible={reporting}
        targetType="rating"
        targetId={activity.id}
        subject="avaliação"
        authorName={activity.actorDisplayName}
        authorAccountId={activity.actorAccountId}
        onClose={() => setReporting(false)}
      />
    </> : null}
  </View>;
}

const styles = StyleSheet.create({
  activity: { width: '100%', maxWidth: dimensions.drawerWidth * 2, alignSelf: 'center', gap: spacing.medium, paddingVertical: spacing.large, borderBottomWidth: borderWidths.thin, borderBottomColor: colors.border },
  authorRow: { flexDirection: 'row', alignItems: 'center', gap: spacing.small, minHeight: dimensions.minimumTouchTarget },
  copy: { flex: 1, minWidth: 0, gap: spacing.small },
  authorName: { color: colors.textPrimary, fontFamily: fontFamily.bold, fontSize: typography.body },
  secondaryText: { color: colors.textSecondary, fontSize: typography.bodySmall, lineHeight: lineHeights.body, fontFamily: fontFamily.regular },
  action: { color: colors.textPrimary, fontSize: typography.bodySmall, fontFamily: fontFamily.medium },
  publication: { flexDirection: 'row', alignItems: 'center', gap: spacing.medium, minHeight: dimensions.minimumTouchTarget },
  pressed: { opacity: opacities.pressed },
  title: { color: colors.textPrimary, fontSize: typography.section, fontFamily: fontFamily.bold },
});