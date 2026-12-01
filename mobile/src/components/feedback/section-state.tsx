import type { ReactNode } from 'react';
import { StyleSheet, View } from 'react-native';

import { EmptyState } from '@/components/ui/empty-state';
import { ErrorState } from '@/components/ui/error-state';
import { Skeleton } from '@/components/ui/skeleton';
import { dimensions, spacing } from '@/theme/tokens';

export type SkeletonShape = 'carousel' | 'rows' | 'stills' | 'block';

type Props = {
  loading: boolean;
  /** Shown when the block failed and has nothing to show; the hook already raised a toast. */
  error?: { message: string; onRetry: () => void; retrying?: boolean } | null;
  /**
   * Shown when the block loaded and has nothing: an invitation, ideally with one action. `brand`
   * adds the brand symbol, only when this block is the whole screen or segment (spec 0033).
   */
  empty?: { title: string; description?: string; action?: { label: string; onPress: () => void }; brand?: boolean } | null;
  /** The form of the content while it loads. */
  skeleton?: SkeletonShape;
  /** What is loading, read by screen readers ("Carregando Em alta"). */
  loadingLabel: string;
  children?: ReactNode;
};

/**
 * The three states of a block of remote data (spec 0020, R14): a skeleton with the shape of the
 * content, an `ErrorState` that says what to do, an `EmptyState` that invites to act, or the
 * content. A block that fails never takes the rest of the screen with it.
 */
export function SectionState({ loading, error, empty, skeleton = 'carousel', loadingLabel, children }: Props) {
  if (loading) {
    return (
      <View
        accessible
        // A named element needs a role on web (aria-label on a bare div is not allowed; spec 0024, R7).
        accessibilityRole="progressbar"
        accessibilityLabel={loadingLabel}
        accessibilityState={{ busy: true }}
        accessibilityLiveRegion="polite"
      >
        <SkeletonFor shape={skeleton} />
      </View>
    );
  }
  if (error) {
    return <ErrorState message={error.message} onRetry={error.onRetry} retrying={error.retrying} />;
  }
  if (empty) {
    return <EmptyState title={empty.title} description={empty.description} action={empty.action} brand={empty.brand} />;
  }
  return <>{children}</>;
}

function SkeletonFor({ shape }: { shape: SkeletonShape }) {
  if (shape === 'block') return <Skeleton height={dimensions.posterHeight} radius="medium" />;
  if (shape === 'rows') {
    return (
      <View style={styles.rows}>
        {[0, 1, 2].map((key) => (
          <View key={key} style={styles.row}>
            <Skeleton width={dimensions.rowPosterWidth} height={dimensions.rowPosterHeight} />
            <View style={styles.lines}>
              <Skeleton width="70%" height={spacing.medium} />
              <Skeleton width="40%" height={spacing.medium} />
            </View>
          </View>
        ))}
      </View>
    );
  }
  const still = shape === 'stills';
  return (
    <View style={styles.carousel}>
      {[0, 1, 2].map((key) => (
        <View key={key} style={styles.item}>
          <Skeleton
            width={still ? dimensions.stillWidth : dimensions.posterWidth}
            height={still ? dimensions.stillHeight : dimensions.posterHeight}
          />
          <Skeleton width="80%" height={spacing.medium} />
        </View>
      ))}
    </View>
  );
}

const styles = StyleSheet.create({
  carousel: { flexDirection: 'row', gap: spacing.medium, overflow: 'hidden' },
  item: { gap: spacing.small },
  rows: { gap: spacing.medium },
  row: { flexDirection: 'row', gap: spacing.medium, alignItems: 'center' },
  lines: { flex: 1, gap: spacing.small },
});
