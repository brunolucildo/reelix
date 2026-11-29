import { StyleSheet, View, type StyleProp, type ViewStyle } from 'react-native';

import EmptyIllustration from '@/assets/brand/ui/empty-state.svg';
import { Button } from '@/components/ui/button';
import { Text } from '@/components/ui/text';
import { dimensions, spacing } from '@/theme/tokens';

type Props = {
  title: string;
  /** Invitation to the next step, not a description of the void. */
  description?: string;
  action?: { label: string; onPress: () => void };
  /** Shows the kit illustration (`assets/brand/ui/empty-state.svg`) above the text. */
  illustration?: boolean;
  align?: 'start' | 'center';
  style?: StyleProp<ViewStyle>;
  testID?: string;
};

export function EmptyState({ title, description, action, illustration = false, align = 'start', style, testID }: Props) {
  const centered = align === 'center';
  return (
    <View testID={testID} style={[styles.container, centered ? styles.centered : null, style]}>
      {illustration ? (
        <View accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
          <EmptyIllustration width={dimensions.illustrationWidth} height={dimensions.illustrationHeight} />
        </View>
      ) : null}
      <Text variant="label" align={centered ? 'center' : undefined}>
        {title}
      </Text>
      {description ? (
        <Text tone="secondary" align={centered ? 'center' : undefined}>
          {description}
        </Text>
      ) : null}
      {action ? <Button label={action.label} variant="secondary" fullWidth={false} onPress={action.onPress} /> : null}
    </View>
  );
}

const styles = StyleSheet.create({
  container: { gap: spacing.small, alignItems: 'flex-start' },
  centered: { alignItems: 'center' },
});
