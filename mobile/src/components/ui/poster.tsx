import { Image } from 'expo-image';
import { StyleSheet, View, type StyleProp, type ViewStyle } from 'react-native';

import { Text } from '@/components/ui/text';
import { colors, dimensions, radii, spacing } from '@/theme/tokens';

const sizes = {
  carousel: { width: dimensions.posterWidth, height: dimensions.posterHeight },
  row: { width: dimensions.rowPosterWidth, height: dimensions.rowPosterHeight },
  thumbnail: { width: dimensions.thumbnailPosterWidth, height: dimensions.thumbnailPosterHeight },
  still: { width: dimensions.stillWidth, height: dimensions.stillHeight },
} as const;

type Props = {
  /** Image address; without it (or when it fails) the title is drawn on a quiet surface. */
  uri?: string | null;
  /** The title the image shows; it labels the image and fills the fallback. */
  title: string;
  size?: keyof typeof sizes;
  /** Hide it from screen readers when the title is already read next to it. */
  decorative?: boolean;
  style?: StyleProp<ViewStyle>;
  testID?: string;
};

/**
 * A poster or still with explicit dimensions and a fallback. Images load lazily and never
 * shift the layout; without an image the title is shown instead of an empty box.
 */
export function Poster({ uri, title, size = 'carousel', decorative = false, style, testID }: Props) {
  const dimension = sizes[size];
  return (
    <View
      accessible={!decorative}
      accessibilityRole={decorative ? undefined : 'image'}
      accessibilityLabel={decorative ? undefined : `Pôster de ${title}`}
      importantForAccessibility={decorative ? 'no-hide-descendants' : 'yes'}
      accessibilityElementsHidden={decorative}
      testID={testID}
      style={[styles.frame, dimension, style]}
    >
      {uri ? (
        <Image source={{ uri }} contentFit="cover" recyclingKey={uri} style={StyleSheet.absoluteFill} />
      ) : (
        <View style={styles.fallback}>
          <Text variant="caption" weight="semiBold" tone="secondary" numberOfLines={3}>
            {title}
          </Text>
        </View>
      )}
    </View>
  );
}

const styles = StyleSheet.create({
  frame: { borderRadius: radii.small, overflow: 'hidden', backgroundColor: colors.surface },
  fallback: { flex: 1, justifyContent: 'flex-end', padding: spacing.small },
});
