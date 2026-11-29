import { type Href, useRouter } from 'expo-router';
import { useState } from 'react';
import { ActivityIndicator, Modal, Pressable, ScrollView, StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import Reanimated, { Easing, useAnimatedStyle, useSharedValue, withTiming } from 'react-native-reanimated';
import { scheduleOnRN } from 'react-native-worklets';
import { useSafeAreaInsets } from 'react-native-safe-area-context';

import { Button } from '@/components/ui/button';
import { AchievementGrid } from '@/features/gamification/components/achievement-grid';
import { UserAvatar } from '@/components/ui/user-avatar';
import { useAuthSession } from '@/providers/auth-provider';
import { ToastViewport, useToast } from '@/providers/toast-provider';
import { useReducedMotion } from '@/lib/use-reduced-motion';
import { colors, dimensions, fontFamily, motion, radii, spacing, typography } from '@/theme/tokens';
import { useGamificationDashboard } from '@/features/gamification/hooks/use-gamification-dashboard';
import { useProfile } from '@/features/profile/hooks/use-profile';
import ProfileIcon from '@/assets/brand/navigation-icons/profile.svg';
import FavoritesIcon from '@/assets/brand/navigation-icons/favorites.svg';
import ListsIcon from '@/assets/brand/navigation-icons/list-add.svg';
import ClockIcon from '@/assets/brand/navigation-icons/clock.svg';
import FriendsIcon from '@/assets/brand/navigation-icons/friends.svg';
import AchievementsIcon from '@/assets/brand/navigation-icons/achievements.svg';
import SettingsIcon from '@/assets/brand/navigation-icons/settings.svg';
import CloseIcon from '@/assets/brand/navigation-icons/close.svg';
import RatingIcon from '@/assets/brand/navigation-icons/rating.svg';

const [x1, y1, x2, y2] = motion.easing.standard;

const destinations: { label: string; href: Href; Icon: typeof ProfileIcon }[] = [
  { label: 'Meu perfil', href: '/profile', Icon: ProfileIcon },
  { label: 'Favoritos', href: { pathname: '/lists', params: { section: 'favorites' } }, Icon: FavoritesIcon },
  { label: 'Minhas listas', href: { pathname: '/lists', params: { section: 'lists' } }, Icon: ListsIcon },
  { label: 'Quero assistir', href: { pathname: '/lists', params: { section: 'watchlist' } }, Icon: ClockIcon },
  { label: 'Acompanhamento', href: '/tracking', Icon: ClockIcon },
  { label: 'Minhas avaliações', href: '/my-ratings', Icon: RatingIcon },
  { label: 'Conquistas', href: '/gamification', Icon: AchievementsIcon },
  { label: 'Amigos e atividades', href: '/social', Icon: FriendsIcon },
  { label: 'Configurações', href: '/settings', Icon: SettingsIcon },
];

export function UserDrawer() {
  const router = useRouter();
  const { session, signOut } = useAuthSession();
  const { showError } = useToast();
  const insets = useSafeAreaInsets();
  const { width } = useWindowDimensions();
  const drawerWidth = Math.min(dimensions.drawerWidth, width - dimensions.minimumTouchTarget);
  const [visible, setVisible] = useState(false);
  const [confirming, setConfirming] = useState(false);
  const [signingOut, setSigningOut] = useState(false);
  const reducedMotion = useReducedMotion();
  const offset = useSharedValue(-dimensions.drawerWidth);
  const drawerMotion = useAnimatedStyle(() => ({ transform: [{ translateX: offset.get() }] }));
  const profile = useProfile('Não foi possível carregar seu perfil. Tente novamente.', Boolean(session));
  const gamification = useGamificationDashboard(Boolean(session) && visible);
  const name = profile.data?.displayName || 'Minha conta';

  const finishClose = (after?: () => void) => {
    setVisible(false);
    setConfirming(false);
    after?.();
  };
  const close = (after?: () => void) => {
    if (signingOut) return;
    if (reducedMotion) {
      offset.set(-drawerWidth);
      finishClose(after);
      return;
    }
    offset.set(withTiming(-drawerWidth, { duration: motion.duration.exit, easing: Easing.bezier(x1, y1, x2, y2) }, (finished) => {
      if (finished) scheduleOnRN(finishClose, after);
    }));
  };
  const logout = async () => {
    setSigningOut(true);
    try {
      await signOut();
      setVisible(false);
    } catch (error) {
      setVisible(false);
      showError(error instanceof Error ? error.message : 'Não foi possível sair da conta.');
    } finally {
      setSigningOut(false);
    }
  };
  const avatar = (large: boolean) => <UserAvatar name={name} avatarKey={profile.data?.avatarKey} uri={profile.data?.avatarUrl} size={large ? dimensions.avatarSize : dimensions.minimumTouchTarget} />;

  return (
    <>
      <Pressable accessibilityRole="button" accessibilityLabel="Abrir menu da conta" accessibilityState={{ expanded: visible }} onPress={() => {
        offset.set(reducedMotion ? 0 : -drawerWidth);
        setVisible(true);
      }} style={styles.trigger}>{avatar(false)}</Pressable>
      <Modal transparent visible={visible} onRequestClose={() => close()} onShow={() => {
        offset.set(reducedMotion ? 0 : withTiming(0, { duration: motion.duration.entrance, easing: Easing.bezier(x1, y1, x2, y2) }));
      }}>
        <View style={styles.overlay}>
          <Pressable accessibilityRole="button" accessibilityLabel="Fechar menu da conta" onPress={() => close()} style={styles.backdrop} />
          <Reanimated.View accessibilityViewIsModal style={[styles.drawer, { width: drawerWidth, paddingTop: insets.top + spacing.medium, paddingBottom: insets.bottom + spacing.medium }, drawerMotion]}>
            <View style={styles.header}>
              <View style={styles.identity}>
                {avatar(true)}
                {gamification.isPending ? (
                  <ActivityIndicator accessibilityLabel="Carregando conquistas" color={colors.brand} />
                ) : null}
                {gamification.data ? (
                  <AchievementGrid compact achievements={gamification.data.achievements.filter((item) => item.isEarned)} />
                ) : null}
              </View>
              <Pressable accessibilityRole="button" accessibilityLabel="Fechar menu" onPress={() => close()} style={styles.iconButton}>
                <CloseIcon width={dimensions.iconSize} height={dimensions.iconSize} />
              </Pressable>
            </View>
            <Text accessibilityRole="header" style={styles.name}>{name}</Text>
            {session?.user.email ? <Text style={styles.email}>{session.user.email}</Text> : null}
            {profile.isError ? <Button label="Atualizar perfil" variant="secondary" onPress={() => void profile.refetch()} /> : null}
            {gamification.isError ? <Button label="Atualizar conquistas" variant="secondary" onPress={() => void gamification.refetch()} /> : null}
            <ScrollView contentContainerStyle={styles.options}>
              {destinations.map(({ label, href, Icon }) => (
                <Pressable key={label} accessibilityRole="button" onPress={() => close(() => router.push(href))} style={({ pressed }) => [styles.option, pressed && styles.pressed]}>
                  <Icon width={dimensions.iconSize} height={dimensions.iconSize} />
                  <Text style={styles.optionLabel}>{label}</Text>
                </Pressable>
              ))}
            </ScrollView>
            {confirming ? (
              <View style={styles.confirmation}>
                <Text accessibilityRole="header" style={styles.optionLabel}>Sair da conta?</Text>
                <Button label="Confirmar saída" loading={signingOut} onPress={() => void logout()} />
                <Button label="Cancelar" disabled={signingOut} variant="secondary" onPress={() => setConfirming(false)} />
              </View>
            ) : (
              <Pressable accessibilityRole="button" onPress={() => setConfirming(true)} style={styles.option}>
                <CloseIcon width={dimensions.iconSize} height={dimensions.iconSize} />
                <Text style={styles.signOutLabel}>Sair da conta</Text>
              </Pressable>
            )}
          </Reanimated.View>
          <ToastViewport />
        </View>
      </Modal>
    </>
  );
}

const styles = StyleSheet.create({
  trigger: { minWidth: dimensions.minimumTouchTarget, minHeight: dimensions.minimumTouchTarget, alignItems: 'center', justifyContent: 'center' },
  avatar: { width: dimensions.minimumTouchTarget, height: dimensions.minimumTouchTarget, borderRadius: radii.pill, backgroundColor: colors.surfaceElevated, alignItems: 'center', justifyContent: 'center' },
  avatarLarge: { width: dimensions.avatarSize, height: dimensions.avatarSize, borderRadius: radii.pill, backgroundColor: colors.surfaceElevated, alignItems: 'center', justifyContent: 'center' },
  initial: { fontFamily: fontFamily.bold, fontSize: typography.section, color: colors.textPrimary },
  overlay: { flex: 1 },
  backdrop: { ...StyleSheet.absoluteFill, backgroundColor: colors.overlayScrim },
  drawer: { position: 'absolute', left: 0, top: 0, bottom: 0, paddingHorizontal: spacing.medium, gap: spacing.small, backgroundColor: colors.surface },
  header: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between' },
  identity: { flex: 1, flexDirection: 'row', alignItems: 'center', gap: spacing.small },
  iconButton: { width: dimensions.minimumTouchTarget, height: dimensions.minimumTouchTarget, justifyContent: 'center', alignItems: 'center' },
  name: { fontFamily: fontFamily.bold, fontSize: typography.section, color: colors.textPrimary },
  email: { fontFamily: fontFamily.regular, fontSize: typography.caption, color: colors.textSecondary },
  options: { paddingVertical: spacing.medium, gap: spacing.extraSmall },
  option: { minHeight: dimensions.minimumTouchTarget, flexDirection: 'row', alignItems: 'center', gap: spacing.medium, paddingVertical: spacing.small },
  optionLabel: { flexShrink: 1, fontFamily: fontFamily.medium, fontSize: typography.body, color: colors.textPrimary },
  signOutLabel: { fontFamily: fontFamily.medium, fontSize: typography.body, color: colors.brandSecondary },
  pressed: { backgroundColor: colors.surfaceElevated, borderRadius: radii.small },
  confirmation: { gap: spacing.small },
});