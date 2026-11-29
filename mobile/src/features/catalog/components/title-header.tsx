import { Backdrop } from '@/components/ui/backdrop';
import { LinearGradient } from 'expo-linear-gradient';
import { useEffect, type ReactNode } from 'react';
import { StyleSheet, View } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import Animated, { Easing, useAnimatedStyle, useSharedValue, withTiming } from 'react-native-reanimated';

import { BackButton } from '@/components/navigation/back-button';
import { DocumentTitle } from '@/components/navigation/document-title';
import { Poster, Text } from '@/components/ui';
import type { CatalogTitle } from '@/features/catalog/api/catalog-api';
import { describeTitle } from '@/features/catalog/components/media-title-row';
import { useReducedMotion } from '@/lib/use-reduced-motion';
import { colors, dimensions, motion, spacing } from '@/theme/tokens';

const [x1, y1, x2, y2] = motion.easing.standard;
const RISE = spacing.small;

type Props = {
  title: CatalogTitle;
  /** The primary action (watched / episodes) and the collection icons, composed by the route. */
  primaryAction: ReactNode;
  secondaryActions: ReactNode;
};

/**
 * The title hero: backdrop behind a scrim that ends in the solid background, the poster over its
 * bottom edge and the title below the image (its contrast never depends on the backdrop). On
 * opening, the backdrop fades in and the poster rises 8 px once — the one orchestrated moment
 * of the app (spec 0020 plan §6); with reduced motion everything is still.
 */
export function TitleHeader({ title, primaryAction, secondaryActions }: Props) {
  const reduced = useReducedMotion();
  const insets = useSafeAreaInsets();
  const shown = useSharedValue(reduced ? 1 : 0);
  const backdropStyle = useAnimatedStyle(() => ({ opacity: shown.get() }));
  const posterStyle = useAnimatedStyle(() => ({ transform: [{ translateY: (1 - shown.get()) * RISE }] }));
  const image = title.backdropUrl ?? title.posterUrl;
  const meta = [describeTitle(title), title.runtimeMinutes ? `${title.runtimeMinutes} min` : null].filter(Boolean).join(', ');

  useEffect(() => {
    if (!reduced) {
      shown.set(withTiming(1, { duration: motion.duration.entrance, easing: Easing.bezier(x1, y1, x2, y2) }));
    }
  }, [reduced, shown]);

  return (
    <View style={styles.container}>
      <View style={[styles.hero, { height: dimensions.heroHeight + insets.top }]}>
        {image ? (
          <Animated.View style={[StyleSheet.absoluteFill, backdropStyle]}>
            <Backdrop uri={image} />
          </Animated.View>
        ) : null}
        <LinearGradient
          pointerEvents="none"
          colors={[colors.overlayScrim, colors.backgroundTransparent, colors.background]}
          locations={[0, 0.4, 1]}
          style={StyleSheet.absoluteFill}
        />
        <View style={[styles.back, { top: insets.top + spacing.small }]}>
          <BackButton />
        </View>
        <Animated.View style={[styles.poster, posterStyle]}>
          <Poster uri={title.posterUrl} title={title.title} size="carousel" decorative />
        </Animated.View>
      </View>
      <View style={styles.titles}>
        <DocumentTitle title={title.title} />
        <Text header variant="title">
          {title.title}
        </Text>
        {title.originalTitle && title.originalTitle !== title.title ? (
          <Text variant="bodySmall" tone="secondary">
            {title.originalTitle}
          </Text>
        ) : null}
        <Text variant="bodySmall" tone="secondary" numeric>
          {meta}
        </Text>
        {title.genres.length > 0 ? (
          <Text variant="bodySmall" tone="secondary">
            {title.genres.join(', ')}
          </Text>
        ) : null}
      </View>
      <View style={styles.actions}>
        <View style={styles.primary}>{primaryAction}</View>
        <View style={styles.secondary}>{secondaryActions}</View>
      </View>
      {title.overview ? (
        <Text variant="body" style={styles.overview}>
          {title.overview}
        </Text>
      ) : null}
    </View>
  );
}

const styles = StyleSheet.create({
  container: { gap: spacing.medium },
  hero: { marginHorizontal: -spacing.medium, marginTop: -spacing.medium, backgroundColor: colors.surface },
  back: { position: 'absolute', left: spacing.medium },
  poster: { position: 'absolute', left: spacing.medium, bottom: -spacing.large },
  titles: { gap: spacing.extraSmall, marginTop: spacing.large },
  actions: { gap: spacing.small },
  primary: { alignSelf: 'stretch' },
  secondary: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.small },
  overview: { maxWidth: dimensions.contentMaxWidth },
});
