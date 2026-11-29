import type { ComponentType } from 'react';
import { View, type StyleProp, type ViewStyle } from 'react-native';
import type { SvgProps } from 'react-native-svg';

import Achievements from '@/assets/brand/navigation-icons/achievements.svg';
import ArrowDown from '@/assets/brand/navigation-icons/arrow-down.svg';
import ArrowUp from '@/assets/brand/navigation-icons/arrow-up.svg';
import Check from '@/assets/brand/navigation-icons/check.svg';
import Clock from '@/assets/brand/navigation-icons/clock.svg';
import Close from '@/assets/brand/navigation-icons/close.svg';
import Eye from '@/assets/brand/navigation-icons/eye.svg';
import Favorites from '@/assets/brand/navigation-icons/favorites.svg';
import Films from '@/assets/brand/navigation-icons/films.svg';
import Friends from '@/assets/brand/navigation-icons/friends.svg';
import Globe from '@/assets/brand/navigation-icons/globe.svg';
import Home from '@/assets/brand/navigation-icons/home.svg';
import ListAdd from '@/assets/brand/navigation-icons/list-add.svg';
import Lock from '@/assets/brand/navigation-icons/lock.svg';
import More from '@/assets/brand/navigation-icons/more.svg';
import Notifications from '@/assets/brand/navigation-icons/notifications.svg';
import Profile from '@/assets/brand/navigation-icons/profile.svg';
import Rating from '@/assets/brand/navigation-icons/rating.svg';
import Search from '@/assets/brand/navigation-icons/search.svg';
import Series from '@/assets/brand/navigation-icons/series.svg';
import Settings from '@/assets/brand/navigation-icons/settings.svg';
import Trash from '@/assets/brand/navigation-icons/trash.svg';
import { iconSizes, opacities } from '@/theme/tokens';

/**
 * Kit icons in use. Unused kit icons (`calendar`, `filter`, `fire`, `pause`, `play`, `share`) stay
 * in `assets/brand/navigation-icons` as a reserve and join this map only when a screen needs them.
 */
const icons = {
  achievements: Achievements,
  'arrow-down': ArrowDown,
  'arrow-up': ArrowUp,
  check: Check,
  clock: Clock,
  close: Close,
  eye: Eye,
  favorites: Favorites,
  films: Films,
  friends: Friends,
  globe: Globe,
  home: Home,
  'list-add': ListAdd,
  lock: Lock,
  more: More,
  notifications: Notifications,
  profile: Profile,
  rating: Rating,
  search: Search,
  series: Series,
  settings: Settings,
  trash: Trash,
} satisfies Record<string, ComponentType<SvgProps>>;

export type IconName = keyof typeof icons;

type Props = {
  name: IconName;
  size?: keyof typeof iconSizes;
  /**
   * The kit draws every icon with a fixed `neutral` stroke, so the tone only dims it (`muted`).
   * Colored icons need `currentColor` in the kit (out of scope, see DESIGN_SYSTEM.md §5.5).
   */
  tone?: 'neutral' | 'muted';
  /** Rotation in degrees, e.g. `arrow-down` at 90 is the "back" arrow. */
  rotate?: 0 | 90 | 180 | 270;
  /** Informative icons pass a label; decorative ones (the default) are hidden from screen readers. */
  accessibilityLabel?: string;
  style?: StyleProp<ViewStyle>;
  testID?: string;
};

export function Icon({ name, size = 'medium', tone = 'neutral', rotate = 0, accessibilityLabel, style, testID }: Props) {
  const Graphic = icons[name];
  const dimension = iconSizes[size];
  const decorative = !accessibilityLabel;
  return (
    <View
      accessible={!decorative}
      accessibilityRole={decorative ? undefined : 'image'}
      accessibilityLabel={accessibilityLabel}
      accessibilityElementsHidden={decorative}
      importantForAccessibility={decorative ? 'no-hide-descendants' : 'yes'}
      testID={testID}
      style={[
        { width: dimension, height: dimension },
        rotate ? { transform: [{ rotate: `${rotate}deg` }] } : null,
        tone === 'muted' ? { opacity: opacities.disabled } : null,
        style,
      ]}
    >
      <Graphic width={dimension} height={dimension} />
    </View>
  );
}
