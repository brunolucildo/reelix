import { Image } from 'expo-image';
import { StyleSheet } from 'react-native';

/**
 * A decorative full-bleed image behind a hero (the title backdrop). It fills its parent, is hidden
 * from screen readers and never carries information: the title is always written below it.
 */
export function Backdrop({ uri }: { uri: string }) {
  return (
    <Image
      source={{ uri }}
      contentFit="cover"
      transition={0}
      style={StyleSheet.absoluteFill}
      accessible={false}
      accessibilityElementsHidden
      importantForAccessibility="no-hide-descendants"
      accessibilityIgnoresInvertColors
    />
  );
}
