import { StyleSheet, View, type StyleProp, type ViewStyle } from 'react-native';

import { Button } from '@/components/ui/button';
import { Text } from '@/components/ui/text';
import { spacing } from '@/theme/tokens';

type Props = {
  /** What failed and how to recover, in pt-BR. The API error itself is shown by the toast. */
  message: string;
  onRetry: () => void;
  retryLabel?: string;
  /** Disables the retry while a new attempt is running. */
  retrying?: boolean;
  style?: StyleProp<ViewStyle>;
  testID?: string;
};

/** Recovery block for a failed load: the message plus a "Tentar novamente" button. */
export function ErrorState({ message, onRetry, retryLabel = 'Tentar novamente', retrying = false, style, testID }: Props) {
  return (
    <View testID={testID} style={[styles.container, style]}>
      <Text accessibilityRole="alert" tone="secondary">
        {message}
      </Text>
      <Button label={retryLabel} variant="secondary" loading={retrying} onPress={onRetry} />
    </View>
  );
}

const styles = StyleSheet.create({
  container: { gap: spacing.small },
});
