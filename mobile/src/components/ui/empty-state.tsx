import { StyleSheet, View, type StyleProp, type ViewStyle } from 'react-native';

import { BrandMark } from '@/components/ui/brand-mark';
import { Button } from '@/components/ui/button';
import { Text } from '@/components/ui/text';
import { spacing } from '@/theme/tokens';

type Props = {
  title: string;
  /** Invitation to the next step, not a description of the void. */
  description?: string;
  action?: { label: string; onPress: () => void };
  /**
   * Shows the brand symbol above the text (spec 0033). Only for empty states that fill a screen or
   * the selected segment; an empty section inside a screen with other content stays text only.
   */
  brand?: boolean;
  align?: 'start' | 'center';
  style?: StyleProp<ViewStyle>;
  testID?: string;
};

export function EmptyState({ title, description, action, brand = false, align = 'start', style, testID }: Props) {
  const centered = align === 'center';
  return (
    <View testID={testID} style={[styles.container, centered ? styles.centered : null, style]}>
      {brand ? <BrandMark variant="symbol" testID="empty-state-brand" /> : null}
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
