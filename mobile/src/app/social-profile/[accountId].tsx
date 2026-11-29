import { useLocalSearchParams, useRouter } from 'expo-router';
import { useState } from 'react';
import { ActivityIndicator, FlatList, Pressable, RefreshControl, StyleSheet, Text, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';

import { Button } from '@/components/ui/button';
import { SegmentedControl } from '@/components/ui/segmented-control';
import { AchievementMedal } from '@/features/gamification/components/achievement-medal';
import { ModalDialog } from '@/components/ui/modal-dialog';
import { BackButton } from '@/components/navigation/back-button';
import type { PublicBadges } from '@/features/gamification/api/gamification-api';
import { FavoritePoster } from '@/features/social/components/favorite-poster';
import { FriendProfileHeader } from '@/features/social/components/friend-profile-header';
import { SocialActivityCard } from '@/features/social/components/social-activity-card';
import { type FriendProfileTab, useFriendProfile } from '@/features/social/hooks/use-friend-profile';
import { borderWidths, colors, dimensions, fontFamily, lineHeights, radii, spacing, typography } from '@/theme/tokens';
import { formatDate } from '@/lib/format';
import ActivityIcon from '@/assets/brand/navigation-icons/clock.svg';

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
  const [favoriteFilter, setFavoriteFilter] = useState<'all' | 'movie' | 'series'>('all');
  const [favoriteLimit, setFavoriteLimit] = useState(12);
  const goBack = () => {
    if (router.canGoBack()) router.back();
    else router.replace('/social');
  };
  const { accountId } = useLocalSearchParams<{ accountId: string }>();
  const { profile, badges, activities, canSeeActivities, relationshipAction, allActivities } =
    useFriendProfile(accountId, tab, () => setManageFriendship(false));

  if (profile.isPending) {
    return (
      <View style={styles.centered}>
        <ActivityIndicator color={colors.brand} size="large" />
      </View>
    );
  }

  if (profile.isError) {
    return (
      <View style={styles.centered}>
        <Text accessibilityRole="header" style={styles.title}>Perfil indisponível</Text>
        <Button label="Tentar novamente" onPress={() => void profile.refetch()} />
        <BackButton onPress={goBack} />
      </View>
    );
  }

  const favorites = profile.data.favorites.filter((favorite) => favoriteFilter === 'all' || favorite.contentType === favoriteFilter);
  const busy = relationshipAction.isPending || profile.isFetching;
  const refresh = async () => {
    await Promise.all([profile.refetch(), badges.refetch(), ...(canSeeActivities ? [activities.refetch()] : [])]);
  };

  return (
    <SafeAreaView style={styles.screen}>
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
        <SegmentedControl appearance="underline" accessibilityLabel="Seções do perfil" options={profileTabs} value={tab} onChange={setTab} />
        {tab === 'overview' || tab === 'badges' ? <>
        <Text style={styles.sectionTitle}>{tab === 'overview' ? 'Medalhas em destaque' : 'Conquistas públicas'}</Text>
        {badges.isPending ? (
          <ActivityIndicator color={colors.brand} />
        ) : badges.isError ? (
          <Pressable accessibilityRole="button" onPress={() => void badges.refetch()}>
            <Text style={styles.body}>Tentar carregar os badges novamente.</Text>
          </Pressable>
        ) : !badges.data.isPublic ? (
          <Text style={styles.body}>Este amigo não compartilha badges.</Text>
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
        <Text style={styles.sectionTitle}>{tab === 'overview' ? 'Na estante de favoritos' : 'Favoritos compartilhados'}</Text>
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
          <View style={styles.sectionHeading}><Text style={styles.sectionTitle}>Atividades recentes</Text>{tab === 'overview' && allActivities.length > 0 ? <Pressable accessibilityRole="button" accessibilityLabel="Ver todas as atividades compartilhadas" onPress={() => setTab('activities')} style={styles.iconButton}><ActivityIcon width={dimensions.iconSize} height={dimensions.iconSize} /></Pressable> : null}</View>
          {!canSeeActivities ? <Text style={styles.body}>As atividades não estão compartilhadas com você.</Text> : activities.isPending ? <ActivityIndicator accessibilityLabel="Carregando atividades" color={colors.brand} /> : activities.isError ? <Button label="Tentar carregar atividades" variant="secondary" onPress={() => void activities.refetch()} /> : allActivities.length === 0 ? <Text style={styles.body}>Ainda não há atividades compartilhadas.</Text> : null}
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
      <ModalDialog visible={manageFriendship} title="Gerenciar amizade" onClose={() => setManageFriendship(false)} busy={relationshipAction.isPending}>
        <Text style={styles.body}>Ao remover {profile.data.displayName}, vocês deixarão de compartilhar atividades. O histórico de ambos será preservado.</Text>
        <Button label="Remover amizade" loading={relationshipAction.isPending} disabled={profile.isFetching} onPress={() => relationshipAction.mutate('remove')} />
        <Button label="Manter amizade" variant="secondary" disabled={relationshipAction.isPending} onPress={() => setManageFriendship(false)} />
      </ModalDialog>
    </SafeAreaView>
  );
}

const styles = StyleSheet.create({
  screen: { flex: 1, backgroundColor: colors.background },
  content: {
    flexGrow: 1,
    padding: spacing.large,
    backgroundColor: colors.background,
  },
  container: {
    width: '100%',
    maxWidth: dimensions.drawerWidth * 2,
    alignSelf: 'center',
    gap: spacing.medium,
  },
  iconButton: { width: dimensions.minimumTouchTarget, minHeight: dimensions.minimumTouchTarget, alignItems: 'center', justifyContent: 'center' },
  section: { gap: spacing.medium },
  sectionHeading: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between' },
  centered: {
    flex: 1,
    alignItems: 'center',
    justifyContent: 'center',
    gap: spacing.medium,
    padding: spacing.large,
    backgroundColor: colors.background,
  },
  title: {
    color: colors.textPrimary,
    fontSize: typography.title,
    fontFamily: fontFamily.extraBold,
  },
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
