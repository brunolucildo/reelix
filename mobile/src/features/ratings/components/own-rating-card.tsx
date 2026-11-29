import { StyleSheet, View } from 'react-native';

import { Button, RatingStars, Skeleton, Text } from '@/components/ui';
import { MediaTitleRow } from '@/features/catalog/components/media-title-row';
import type { OwnRatingEntry } from '@/features/ratings/api/ratings-api';
import { useRatedTitle } from '@/features/ratings/hooks/use-own-ratings';
import { formatDate } from '@/lib/format';
import { borderWidths, colors, dimensions, spacing } from '@/theme/tokens';

/** A rating the viewer gave, as a title row with the stars, who sees it and when. */
export function OwnRatingCard({ rating }: { rating: OwnRatingEntry }) {
  const title = useRatedTitle(rating);
  const audience = rating.audience === 'private' ? 'Só você vê' : 'Pública';
  const target = rating.targetType === 'episode' ? 'Nota de episódio. ' : '';
  const details = (
    <View style={styles.details}>
      <RatingStars value={rating.score} label="Sua nota" size="small" />
      <Text variant="caption" tone="secondary">
        {`${target}${audience}, ${formatDate(rating.updatedAt)}`}
      </Text>
    </View>
  );

  if (title.data) {
    return <MediaTitleRow title={title.data}>{details}</MediaTitleRow>;
  }
  return (
    <View style={styles.pending}>
      {title.isFetching ? (
        <View accessible accessibilityRole="progressbar" accessibilityLabel="Carregando título" style={styles.skeleton}>
          <Skeleton width={dimensions.rowPosterWidth} height={dimensions.rowPosterHeight} />
          <Skeleton width="60%" height={spacing.medium} />
        </View>
      ) : (
        <Text variant="body" tone="secondary">Título ainda não disponível.</Text>
      )}
      {details}
      {title.isError ? <Button label="Carregar título" variant="secondary" size="sm" onPress={() => void title.refetch()} /> : null}
    </View>
  );
}

const styles = StyleSheet.create({
  details: { gap: spacing.extraSmall },
  pending: {
    gap: spacing.small,
    paddingVertical: spacing.medium,
    borderBottomWidth: borderWidths.thin,
    borderBottomColor: colors.border,
  },
  skeleton: { flexDirection: 'row', alignItems: 'center', gap: spacing.medium },
});
