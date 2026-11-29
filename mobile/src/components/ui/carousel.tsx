import type { ReactElement } from 'react';
import { FlatList, StyleSheet, type ListRenderItem } from 'react-native';

import { spacing } from '@/theme/tokens';

type Props<T> = {
  data: readonly T[];
  keyExtractor: (item: T) => string;
  renderItem: ListRenderItem<T>;
  /** What the carousel lists, for screen readers. */
  accessibilityLabel: string;
  onEndReached?: () => void;
  footer?: ReactElement | null;
  testID?: string;
};

/** A horizontal, virtualized row of titles (posters or stills) with the standard spacing. */
export function Carousel<T>({ data, keyExtractor, renderItem, accessibilityLabel, onEndReached, footer, testID }: Props<T>) {
  return (
    <FlatList
      horizontal
      data={data}
      keyExtractor={keyExtractor}
      renderItem={renderItem}
      accessibilityLabel={accessibilityLabel}
      showsHorizontalScrollIndicator={false}
      contentContainerStyle={styles.content}
      onEndReached={onEndReached}
      onEndReachedThreshold={0.5}
      ListFooterComponent={footer ?? undefined}
      initialNumToRender={4}
      testID={testID}
    />
  );
}

const styles = StyleSheet.create({
  content: { gap: spacing.medium, paddingEnd: spacing.medium },
});
