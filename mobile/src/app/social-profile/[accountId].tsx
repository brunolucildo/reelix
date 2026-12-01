import { useLocalSearchParams, useRouter } from 'expo-router';
import { useEffect, useState } from 'react';
import { FlatList, Pressable, RefreshControl, StyleSheet, Text, View } from 'react-native';

import { SectionState } from '@/components/feedback/section-state';
import { ScreenHeader } from '@/components/navigation/screen-header';
import { Button, ConfirmDialog, EmptyState, ErrorState, Screen, SectionHeader, Skeleton } from '@/components/ui';
import { SegmentedControl } from '@/components/ui/segmented-control';
import { useAccount } from '@/features/account/hooks/use-account';
import { AchievementMedal } from '@/features/gamification/components/achievement-medal';
import { ModalDialog } from '@/components/ui/modal-dialog';
import type { PublicBadges } from '@/features/gamification/api/gamification-api';
import { BlockPersonDialog } from '@/features/moderation/components/block-person-dialog';
import { ReportDialog } from '@/features/moderation/components/report-dialog';
import { FavoritePoster } from '@/features/social/components/favorite-poster';
import { FriendProfileHeader } from '@/features/social/components/friend-profile-header';
import { SocialActivityCard } from '@/features/social/components/social-activity-card';
import { type FriendProfileTab, useFriendProfile } from '@/features/social/hooks/use-friend-profile';
import { borderWidths, colors, dimensions, fontFamily, lineHeights, radii, spacing, typography } from '@/theme/tokens';
import { isNotFoundError } from '@/lib/api-error';
import { formatDate } from '@/lib/format';

const profileTabs = [
  { value: 'overview', label: 'Visão geral', icon: 'profile' },
  { value: 'activities', label: 'Atividades', icon: 'clock' },
  { value: 'favorites', label: 'Favoritos', icon: 'favorites' },
  { value: 'badges', label: 'Conquistas', icon: 'achievements' },
] as const;

export default function SocialProfileScreen() {
  const router = useRouter();
  const [tab, setTab] = useState<FriendProfileTab>('overview');
  const [selectedBadge, setSelectedBadge] = useState<PublicBadges['badges'][number] | null>(null);
  const [manageFriendship, setManageFriendship] = useState(false);
  const [reportingProfile, setReportingProfile] = useState(false);
  const [blocking, setBlocking] = useState(false);
  const [favoriteFilter, setFavoriteFilter] = useState<'all' | 'movie' | 'series'>('all');
  const [favoriteLimit, setFavoriteLimit] = useState(12);
  const goBack = () => {
    if (router.canGoBack()) router.back();
    else router.replace('/social');
  };
  const { accountId } = useLocalSearchParams<{ accountId: string }>();
  const { profile, badges, activities, canSeeActivities, relationshipAction, allActivities } =
    useFriendProfile(accountId, tab, () => setManageFriendship(false));

  // A link to the own profile opens the Profile tab instead of a "friend" screen (spec 0029, R5). The
  // API answers 404 for an account with no profile row yet, so the own id is also checked here.
  const account = useAccount(true);
  const isSelf =
    profile.data?.isSelf === true ||
    (Boolean(accountId) && account.data?.id.toLowerCase() === accountId.toLowerCase());
  useEffect(() => {
    if (isSelf) {
      router.replace('/profile');
    }
  }, [isSelf, router]);

  if (profile.isPending || isSelf) {
    return (
      <Screen gap="large">
        <ScreenHeader title="Perfil" back={goBack} />
        <View accessible accessibilityRole="progressbar" accessibilityLabel="Carregando perfil" accessibilityLiveRegion="polite" style={styles.container}>
          <Skeleton width={dimensions.minimumTouchTarget * 2} height={dimensions.minimumTouchTarget * 2} radius="pill" />
          <Skeleton width="60%" height={spacing.large} />
          <Skeleton height={dimensions.controlHeight} radius="medium" />
        </View>
      </Screen>
    );
  }

  // Private, deactivated and unknown profiles all answer 404 and look the same: the screen never
  // says which one it is (spec 0029, R5).
  if (profile.isError && isNotFoundError(profile.error) && !account.isPending) {
    return (
      <Screen gap="large">
        <ScreenHeader title="Perfil indisponível" back={goBack} />
        <EmptyState
          brand
          title="Este perfil não está disponível."
          description="O perfil pode ser privado, não existir mais ou o link pode estar incorreto."
          action={{ label: 'Ir para o Social', onPress: () => router.replace('/social') }}
        />
      </Screen>
    );
  }

  if (profile.isError) {
    return (
      <Screen gap="large">
        <ScreenHeader title="Perfil indisponível" back={goBack} />
        <ErrorState message="Não foi possível carregar este perfil." onRetry={() => void profile.refetch()} retrying={profile.isFetching} />
      </Screen>
    );
  }

  const favorites = profile.data.favorites.filter((favorite) => favoriteFilter === 'all' || favorite.contentType === favoriteFilter);
  const busy = relationshipAction.isPending || profile.isFetching;
  const refresh = async () => {
    await Promise.all([profile.refetch(), badges.refetch(), ...(canSeeActivities ? [activities.refetch()] : [])]);
  };

  return (
    <Screen scroll="none" contentStyle={styles.frame}>
    <FlatList
      data={canSeeActivities && (tab === 'overview' || tab === 'activities') ? allActivities.slice(0, tab === 'overview' ? 2 : undefined) : []}
      keyExtractor={(activity) => `${activity.activityType}-${activity.id}`}
      renderItem={({ item }) => <SocialActivityCard activity={item} />}
      contentContainerStyle={styles.content}
      refreshControl={<RefreshControl refreshing={profile.isRefetching} onRefresh={() => void refresh()} tintColor={colors.brand} />}
      onEndReached={() => { if (tab === 'activities' && activities.hasNextPage && !activities.isFetching && !activities.isError) void activities.fetchNextPage(); }}
      onEndReachedThreshold={0.4}
      ListHeaderComponent={
      <View style={styles.container}>
        <FriendProfileHeader
          profile={profile.data}
          badges={badges.data}
          busy={busy}
          isActing={relationshipAction.isPending}
          onAction={(action) => relationshipAction.mutate(action)}
          onManage={() => setManageFriendship(true)}
          onBack={goBack}
          onSelectTab={setTab}
        />
        {!profile.data.isSelf ? (
          <View style={styles.safety}>
            <Button label="Denunciar perfil" variant="quiet" size="sm" onPress={() => setReportingProfile(true)} />
            <Button label="Bloquear" variant="quiet" size="sm" onPress={() => setBlocking(true)} />
          </View>
        ) : null}
        <SegmentedControl appearance="underline" accessibilityLabel="Seções do perfil" options={profileTabs} value={tab} onChange={setTab} />
        {tab === 'overview' || tab === 'badges' ? <>
        <SectionHeader title={tab === 'overview' ? 'Medalhas em destaque' : 'Conquistas públicas'} />
        {badges.isPending || badges.isError ? (
          <SectionState
            loading={badges.isPending}
            loadingLabel="Carregando conquistas"
            skeleton="block"
            error={badges.isError ? { message: 'Não foi possível carregar as conquistas.', onRetry: () => void badges.refetch(), retrying: badges.isFetching } : null}
          />
        ) : !badges.data.isPublic ? (
          <Text style={styles.body}>As conquistas não estão compartilhadas com você.</Text>
        ) : badges.data.badges.length === 0 ? (
          <Text style={styles.body}>Ainda não há conquistas públicas.</Text>
        ) : (
          <View style={styles.grid}>{badges.data.badges.slice(0, tab === 'overview' ? 4 : undefined).map((badge) => (
            <Pressable key={badge.code} accessibilityRole="button" accessibilityLabel={`Ver conquista ${badge.title}`} onPress={() => setSelectedBadge(badge)} style={styles.badge}>
              <AchievementMedal
                code={badge.code}
                title={badge.title}
                earned
                size={dimensions.avatarSize}
              />
            </Pressable>
          ))}</View>
        )}
        </> : null}
        {tab === 'overview' || tab === 'favorites' ? <>
        <SectionHeader title={tab === 'overview' ? 'Favoritos' : 'Favoritos compartilhados'} />
        {tab === 'favorites' && profile.data.favoritesShared ? (
          <SegmentedControl
            appearance="underline"
            stretch={false}
            accessibilityLabel="Filtrar favoritos"
            options={[{ value: 'all', label: 'Todos' }, { value: 'movie', label: 'Filmes' }, { value: 'series', label: 'Séries' }]}
            value={favoriteFilter}
            onChange={setFavoriteFilter}
          />
        ) : null}
        {profile.data.favorites.length === 0 ? (
          <Text style={styles.body}>{profile.data.favoritesShared ? 'Ainda não há favoritos compartilhados.' : 'Os favoritos não estão compartilhados com você.'}</Text>
        ) : (
          <View style={styles.grid}>{(tab === 'overview' ? profile.data.favorites.slice(0, 4) : favorites.slice(0, favoriteLimit)).map((favorite) => <FavoritePoster key={favorite.titleId} favorite={favorite} />)}</View>
        )}
        {tab === 'favorites' && favorites.length > favoriteLimit ? <Button label="Mais favoritos" variant="secondary" onPress={() => setFavoriteLimit((limit) => limit + 12)} /> : null}
        {tab === 'favorites' && profile.data.favorites.length > 0 && favorites.length === 0 ? <Text style={styles.body}>Nenhum favorito deste tipo.</Text> : null}
        {tab === 'overview' && profile.data.favorites.length > 4 ? <Button label="Ver todos os favoritos" variant="secondary" onPress={() => setTab('favorites')} /> : null}
        </> : null}
        {tab === 'overview' || tab === 'activities' ? <View style={styles.section}>
          <SectionHeader
            title="Atividades recentes"
            action={tab === 'overview' && allActivities.length > 0 ? { label: 'Ver todas', onPress: () => setTab('activities') } : undefined}
          />
          {!canSeeActivities ? <Text style={styles.body}>As atividades não estão compartilhadas com você.</Text> : (
            <SectionState
              loading={activities.isPending}
              loadingLabel="Carregando atividades"
              skeleton="rows"
              error={activities.isError ? { message: 'Não foi possível carregar as atividades.', onRetry: () => void activities.refetch(), retrying: activities.isFetching } : null}
            >
              {allActivities.length === 0 ? <Text style={styles.body}>Ainda não há atividades compartilhadas.</Text> : null}
            </SectionState>
          )}
        </View> : null}
      </View>
      }
      ListFooterComponent={tab === 'activities' && activities.hasNextPage ? <View style={styles.container}><Button label="Mais atividades" variant="secondary" loading={activities.isFetchingNextPage} onPress={() => void activities.fetchNextPage()} /></View> : undefined}
    />
      <ModalDialog visible={selectedBadge !== null} title={selectedBadge?.title ?? 'Conquista'} onClose={() => setSelectedBadge(null)}>
        {selectedBadge ? <>
          <AchievementMedal code={selectedBadge.code} title={selectedBadge.title} earned size={dimensions.avatarSize * 2} />
          <Text style={styles.sectionTitle}>Critério de desbloqueio</Text>
          <Text style={styles.body}>{selectedBadge.description}</Text>
          <Text style={styles.badgeDate}>Conquistada em {formatDate(selectedBadge.firstEarnedAt)}</Text>
        </> : null}
      </ModalDialog>
      <ReportDialog
        visible={reportingProfile}
        targetType="profile"
        targetId={accountId}
        subject="perfil"
        authorName={profile.data.displayName}
        authorAccountId={accountId}
        onClose={() => setReportingProfile(false)}
      />
      <BlockPersonDialog
        visible={blocking}
        accountId={accountId}
        displayName={profile.data.displayName}
        onClose={() => setBlocking(false)}
      />
      <ConfirmDialog
        visible={manageFriendship}
        title="Remover amizade?"
        description={`Você deixará de compartilhar atividades com ${profile.data.displayName}. O histórico de vocês não será apagado.`}
        confirmLabel="Remover amizade"
        cancelLabel="Manter amizade"
        destructive
        busy={relationshipAction.isPending}
        onConfirm={() => relationshipAction.mutate('remove')}
        onCancel={() => setManageFriendship(false)}
      />
    </Screen>
  );
}

const styles = StyleSheet.create({
  safety: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.small },
  frame: { flex: 1 },
  content: { flexGrow: 1, paddingBottom: spacing.large },
  container: {
    width: '100%',
    maxWidth: dimensions.drawerWidth * 2,
    alignSelf: 'center',
    gap: spacing.medium,
  },
  section: { gap: spacing.medium },
  sectionTitle: {
    marginTop: spacing.small,
    color: colors.textPrimary,
    fontSize: typography.section,
    fontFamily: fontFamily.bold,
  },
  body: {
    color: colors.textSecondary,
    fontSize: typography.body,
    lineHeight: lineHeights.section,
    fontFamily: fontFamily.regular,
  },
  badge: {
    minWidth: dimensions.minimumTouchTarget,
    minHeight: dimensions.minimumTouchTarget,
    padding: spacing.medium,
    borderWidth: borderWidths.thin,
    borderColor: colors.border,
    borderRadius: radii.small,
    backgroundColor: colors.surface,
  },
  grid: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.medium },
  badgeDate: {
    color: colors.textSecondary,
    fontSize: typography.caption,
    fontFamily: fontFamily.regular,
  },
});
