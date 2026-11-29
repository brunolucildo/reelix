import { Pressable, StyleSheet, View } from 'react-native';

import { Text } from '@/components/ui/text';
import { colors, dimensions, spacing } from '@/theme/tokens';

type Props = {
  title: string;
  /** A link to the full content of the section, e.g. "Ver tudo". */
  action?: { label: string; onPress: () => void; accessibilityLabel?: string };
  testID?: string;
};

/** The title of a section of a screen, with an optional link to see everything. No label above it. */
export function SectionHeader({ title, action, testID }: Props) {
  return (
    <View style={styles.row} testID={testID}>
      <Text header variant="section" style={styles.title}>
        {title}
      </Text>
      {action ? (
        <Pressable
          accessibilityRole="link"
          accessibilityLabel={action.accessibilityLabel ?? `${action.label}: ${title}`}
          onPress={action.onPress}
          style={({ pressed }) => [styles.action, pressed && styles.pressed]}
        >
          <Text variant="label" tone="accent">
            {action.label}
          </Text>
        </Pressable>
      ) : null}
    </View>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.small },
  title: { flex: 1 },
  action: { minHeight: dimensions.minimumTouchTarget, justifyContent: 'center', paddingHorizontal: spacing.extraSmall },
  pressed: { backgroundColor: colors.surface },
});
