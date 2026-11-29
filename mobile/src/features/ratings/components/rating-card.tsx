import { useState } from 'react';
import { StyleSheet, View } from 'react-native';

import { SectionState } from '@/components/feedback/section-state';
import { Button, ConfirmDialog, RatingStars, Text, describeRating } from '@/components/ui';
import { AudienceSelector } from '@/features/ratings/components/audience-selector';
import { reviewsStyles as shared } from '@/features/ratings/components/reviews-styles';
import type { ReviewTarget } from '@/features/ratings/hooks/use-review-cache';
import { useRatingEditor } from '@/features/ratings/hooks/use-rating-editor';
import { formatNumber } from '@/lib/format';
import { spacing } from '@/theme/tokens';

/** "Sua nota": public average, the adjustable stars (half steps), audience, save and remove. */
export function RatingCard({ target }: { target: ReviewTarget }) {
  const { rating, selectedScore, audience, setScore, setAudience, save, remove } = useRatingEditor(target, true);
  const [confirmingRemoval, setConfirmingRemoval] = useState(false);

  return (
    <View style={shared.card}>
      <Text header variant="label">Sua nota</Text>
      <SectionState
        loading={rating.isPending}
        skeleton="block"
        loadingLabel="Carregando sua nota"
        error={rating.isError ? {
          message: 'Não deu para carregar as notas. Tente de novo.',
          onRetry: () => void rating.refetch(),
          retrying: rating.isRefetching,
        } : null}
      >
        {rating.data ? (
          <View style={styles.body}>
            {rating.data.averageScore === null ? (
              <Text variant="bodySmall" tone="secondary">Ninguém publicou uma nota ainda.</Text>
            ) : (
              <View style={styles.public}>
                <RatingStars value={rating.data.averageScore} label="Média pública" size="small" />
                <Text variant="bodySmall" tone="secondary" numeric>
                  {formatNumber(rating.data.averageScore, { maximumFractionDigits: 1 })} de {formatNumber(rating.data.publicCount)}{' '}
                  {rating.data.publicCount === 1 ? 'nota pública' : 'notas públicas'}
                </Text>
              </View>
            )}
            <RatingStars
              value={selectedScore ?? 0}
              label="Sua nota"
              onChange={setScore}
              disabled={save.isPending || remove.isPending}
            />
            <Text variant="bodySmall" tone="secondary" accessibilityLiveRegion="polite">
              {selectedScore === null ? 'Toque numa estrela para dar sua nota. Toque de novo para meia estrela.' : `Sua nota: ${describeRating(selectedScore)}`}
            </Text>
            <AudienceSelector disabled={save.isPending || remove.isPending} audience={audience} onChange={setAudience} />
            <Button
              label={rating.data.myRating ? 'Atualizar nota' : 'Salvar nota'}
              loading={save.isPending}
              disabled={selectedScore === null}
              onPress={() => save.mutate()}
            />
            {rating.data.myRating ? (
              <Button label="Remover nota" variant="quiet" loading={remove.isPending} onPress={() => setConfirmingRemoval(true)} />
            ) : null}
          </View>
        ) : null}
      </SectionState>
      <ConfirmDialog
        visible={confirmingRemoval}
        title="Remover sua nota?"
        description="A nota sai da média pública e do seu histórico de avaliações."
        confirmLabel="Remover nota"
        cancelLabel="Manter nota"
        destructive
        busy={remove.isPending}
        onCancel={() => setConfirmingRemoval(false)}
        onConfirm={() => remove.mutate(undefined, { onSettled: () => setConfirmingRemoval(false) })}
      />
    </View>
  );
}

const styles = StyleSheet.create({
  body: { gap: spacing.medium },
  public: { gap: spacing.extraSmall },
});
