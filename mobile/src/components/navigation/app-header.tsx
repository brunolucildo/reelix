import { useRouter } from 'expo-router';
import { Pressable, StyleSheet, View } from 'react-native';

import { UserDrawer } from '@/components/navigation/user-drawer';
import { Badge } from '@/components/ui/badge';
import { useUnreadCount } from '@/features/notifications/hooks/use-unread-count';
import { colors, dimensions, radii, spacing } from '@/theme/tokens';
import Logo from '@/assets/brand/logos/logo-white.svg';
import NotificationsIcon from '@/assets/brand/navigation-icons/notifications.svg';
import SearchIcon from '@/assets/brand/navigation-icons/search.svg';

export function AppHeader() {
  const router = useRouter();
  const count = useUnreadCount();

  return (
    <View style={styles.header}>
      <View style={styles.brand}>
        <Logo
          width={dimensions.logoWidth}
          height={dimensions.logoHeight}
          accessibilityLabel="Reelix"
        />
      </View>
      <Pressable
        accessibilityLabel="Pesquisar no catálogo"
        accessibilityRole="button"
        onPress={() => router.push('/search')}
        style={styles.iconButton}
      >
        <SearchIcon width={dimensions.iconSize} height={dimensions.iconSize} />
      </Pressable>
      <Pressable
        accessibilityLabel={count > 0 ? `Notificações, ${count} não lidas` : 'Notificações'}
        accessibilityRole="button"
        onPress={() => router.push('/notifications')}
        style={styles.iconButton}
      >
        <NotificationsIcon width={dimensions.iconSize} height={dimensions.iconSize} />
        <Badge count={count} style={styles.unreadBadge} />
      </Pressable>
      <UserDrawer />
    </View>
  );
}

const styles = StyleSheet.create({
  header: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    gap: spacing.small,
  },
  brand: {
    flex: 1,
  },
  iconButton: {
    minWidth: dimensions.minimumTouchTarget,
    minHeight: dimensions.minimumTouchTarget,
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: radii.pill,
    backgroundColor: colors.surfaceElevated,
  },
  unreadBadge: {
    position: 'absolute',
    top: 0,
    right: 0,
  },
});
