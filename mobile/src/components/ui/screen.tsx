import type { ReactElement, ReactNode } from 'react';
import { ScrollView, StyleSheet, View, type RefreshControlProps, type StyleProp, type ViewStyle } from 'react-native';
import { SafeAreaView, type Edge } from 'react-native-safe-area-context';

import { colors, spacing } from '@/theme/tokens';

type Props = {
  children: ReactNode;
  /** Safe-area edges to respect (all by default). */
  edges?: readonly Edge[];
  /**
   * `scroll` wraps the content in a `ScrollView`. Long lists use `none` and render a `FlatList` as the
   * child, so the list owns the scrolling.
   */
  scroll?: 'scroll' | 'none';
  /** Caps the content width (e.g. `dimensions.formMaxWidth`) and centers it. */
  contentMaxWidth?: number;
  /** Vertically centers short content (auth screens). */
  centered?: boolean;
  /** Gap between direct children. */
  gap?: keyof typeof spacing;
  refreshControl?: ReactElement<RefreshControlProps>;
  style?: StyleProp<ViewStyle>;
  contentStyle?: StyleProp<ViewStyle>;
  testID?: string;
};

const ALL_EDGES: readonly Edge[] = ['top', 'right', 'bottom', 'left'];

/** Screen frame: safe area, `background`, `spacing.medium` gutter and keyboard-friendly scrolling. */
export function Screen({
  children,
  edges = ALL_EDGES,
  scroll = 'scroll',
  contentMaxWidth,
  centered = false,
  gap = 'large',
  refreshControl,
  style,
  contentStyle,
  testID,
}: Props) {
  const inner = (
    <View style={[styles.inner, scroll === 'none' ? styles.fill : null, { gap: spacing[gap] }, contentMaxWidth ? { maxWidth: contentMaxWidth } : null, contentStyle]}>
      {children}
    </View>
  );

  return (
    <SafeAreaView edges={edges} testID={testID} style={[styles.screen, style]}>
      {scroll === 'scroll' ? (
        <ScrollView
          keyboardShouldPersistTaps="handled"
          refreshControl={refreshControl}
          contentContainerStyle={[styles.content, centered ? styles.centered : null]}
        >
          {inner}
        </ScrollView>
      ) : (
        <View style={[styles.content, styles.fill, centered ? styles.centered : null]}>{inner}</View>
      )}
    </SafeAreaView>
  );
}

const styles = StyleSheet.create({
  screen: { flex: 1, backgroundColor: colors.background },
  content: { flexGrow: 1, padding: spacing.medium },
  fill: { flex: 1 },
  centered: { justifyContent: 'center' },
  inner: { width: '100%', alignSelf: 'center' },
});
