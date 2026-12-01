import type { ReactNode } from 'react';
import { Pressable, StyleSheet, View } from 'react-native';
import { useRouter } from 'expo-router';

import { BackButton } from '@/components/navigation/back-button';
import { DocumentTitle } from '@/components/navigation/document-title';
import { Badge } from '@/components/ui/badge';
import { BrandMark } from '@/components/ui/brand-mark';
import { Icon } from '@/components/ui/icon';
import { Text } from '@/components/ui/text';
import { UserAvatar } from '@/components/ui/user-avatar';
import { useUnreadCount } from '@/features/notifications/hooks/use-unread-count';
import { useProfile } from '@/features/profile/hooks/use-profile';
import { colors, dimensions, radii, spacing } from '@/theme/tokens';

type Props = {
  /** The one title of the screen, announced as its header. */
  title: string;
  /** A short line under the title (state, count); never a label above it. */
  subtitle?: string;
  /** Stack screens show "Voltar"; tabs do not. */
  back?: boolean | (() => void);
  /** Controls on the right of the title (e.g. `HeaderActions`). */
  actions?: ReactNode;
  /**
   * The brand symbol beside the title (spec 0033): only on the five tabs, so the app is
   * recognizable while browsing. Decorative; the title stays the one header.
   */
  brand?: boolean;
};

/**
 * The header of every screen (spec 0020): one left-aligned title, optional back arrow above it
 * and actions on the right. Nothing sits above the title but navigation.
 */
export function ScreenHeader({ title, subtitle, back, actions, brand = false }: Props) {
  return (
    <View style={styles.container}>
      <DocumentTitle title={title} />
      {back ? <BackButton onPress={typeof back === 'function' ? back : undefined} /> : null}
      <View style={styles.row}>
        <View style={styles.titles}>
          <View style={styles.titleLine}>
            {brand ? <BrandMark variant="symbolSmall" testID="screen-header-brand" /> : null}
            <Text header variant="display" style={styles.title}>
              {title}
            </Text>
          </View>
          {subtitle ? (
            <Text variant="bodySmall" tone="secondary">
              {subtitle}
            </Text>
          ) : null}
        </View>
        {actions ? <View style={styles.actions}>{actions}</View> : null}
      </View>
    </View>
  );
}

/** The notifications bell, with the unread count, and optionally the caller's avatar (to Perfil). */
export function HeaderActions({ avatar = false }: { avatar?: boolean }) {
  const router = useRouter();
  const count = useUnreadCount();
  const profile = useProfile('Não foi possível carregar seu perfil.', avatar);
  const name = profile.data?.displayName ?? 'você';

  return (
    <>
      <Pressable
        accessibilityRole="button"
        accessibilityLabel={count > 0 ? `Notificações, ${count} não lidas` : 'Notificações'}
        onPress={() => router.push('/notifications')}
        style={({ pressed }) => [styles.iconButton, pressed && styles.pressed]}
      >
        <Icon name="notifications" />
        <Badge count={count} style={styles.badge} />
      </Pressable>
      {avatar ? (
        <Pressable
          accessibilityRole="button"
          accessibilityLabel="Abrir seu perfil"
          onPress={() => router.navigate('/profile')}
          style={({ pressed }) => [styles.iconButton, pressed && styles.pressed]}
        >
          <UserAvatar name={name} avatarKey={profile.data?.avatarKey} size={dimensions.minimumTouchTarget - spacing.extraSmall} />
        </Pressable>
      ) : null}
    </>
  );
}

const styles = StyleSheet.create({
  container: { gap: spacing.small },
  row: { flexDirection: 'row', alignItems: 'flex-start', gap: spacing.small },
  titles: { flex: 1, gap: spacing.extraSmall },
  titleLine: { flexDirection: 'row', alignItems: 'center', gap: spacing.small },
  title: { flexShrink: 1 },
  actions: { flexDirection: 'row', alignItems: 'center', gap: spacing.small },
  iconButton: {
    minWidth: dimensions.minimumTouchTarget,
    minHeight: dimensions.minimumTouchTarget,
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: radii.pill,
  },
  pressed: { backgroundColor: colors.surface },
  badge: { position: 'absolute', top: 0, right: 0 },
});
