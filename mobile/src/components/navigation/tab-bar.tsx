import type { BottomTabBarProps } from 'expo-router/tabs';
import { Pressable, StyleSheet, View } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';

import { Icon, type IconName } from '@/components/ui/icon';
import { Text } from '@/components/ui/text';
import { borderWidths, colors, dimensions, radii, spacing, textScale } from '@/theme/tokens';

/** The five tabs (Q4, option B), in order; `name` is the route inside `app/(tabs)`. */
export const tabs: readonly { name: string; label: string; icon: IconName }[] = [
  { name: 'home', label: 'Início', icon: 'home' },
  { name: 'search', label: 'Buscar', icon: 'search' },
  { name: 'lists', label: 'Minha Lista', icon: 'films' },
  { name: 'social', label: 'Amigos', icon: 'friends' },
  { name: 'profile', label: 'Perfil', icon: 'profile' },
];

/**
 * The app's bottom tab bar. The active tab is marked by a filled pill behind the icon, a heavier
 * label and the `selected` state for screen readers — never by color alone. Each tab is a
 * 44 px+ target and the bar sits above the bottom safe area.
 */
export function TabBar({ state, emitter, navigateToTab }: BottomTabBarProps) {
  const insets = useSafeAreaInsets();

  return (
    <View accessibilityRole="tablist" style={[styles.bar, { paddingBottom: insets.bottom }]}>
      {tabs.map((tab) => {
        const index = state.routes.findIndex((route) => route.name === tab.name);
        if (index < 0) return null;
        const route = state.routes[index];
        const focused = state.index === index;
        const open = () => {
          const event = emitter.emit({ type: 'tabPress', target: route.key, canPreventDefault: true });
          if (!focused && !event.defaultPrevented) navigateToTab(route.key);
        };
        return (
          <Pressable
            key={tab.name}
            accessibilityRole="tab"
            accessibilityLabel={tab.label}
            accessibilityState={{ selected: focused }}
            onPress={open}
            style={({ pressed }) => [styles.tab, pressed && styles.pressed]}
          >
            <View style={[styles.indicator, focused && styles.indicatorActive]}>
              <Icon name={tab.icon} />
            </View>
            <Text
              variant="caption"
              weight={focused ? 'semiBold' : 'regular'}
              tone={focused ? 'primary' : 'secondary'}
              numberOfLines={1}
              maxFontSizeMultiplier={textScale.maxFontSizeMultiplier}
            >
              {tab.label}
            </Text>
          </Pressable>
        );
      })}
    </View>
  );
}

const styles = StyleSheet.create({
  bar: {
    flexDirection: 'row',
    backgroundColor: colors.background,
    borderTopWidth: borderWidths.thin,
    borderTopColor: colors.border,
  },
  tab: {
    flex: 1,
    minHeight: dimensions.tabBarHeight,
    alignItems: 'center',
    justifyContent: 'center',
    gap: spacing.extraSmall,
  },
  pressed: { backgroundColor: colors.surface },
  indicator: {
    width: dimensions.tabIndicatorWidth,
    height: dimensions.tabIndicatorHeight,
    borderRadius: radii.pill,
    alignItems: 'center',
    justifyContent: 'center',
  },
  indicatorActive: { backgroundColor: colors.brandSurface },
});
