import type { UseQueryResult } from '@tanstack/react-query';
import { useState, type ReactNode } from 'react';
import { StyleSheet, View } from 'react-native';

import { Button, ConfirmDialog, Skeleton, Text } from '@/components/ui';
import type { CatalogTitle } from '@/features/catalog/api/catalog-api';
import { MediaTitleRow } from '@/features/catalog/components/media-title-row';
import type { TitleReference } from '@/features/lists/api/lists-api';
import { dimensions, spacing } from '@/theme/tokens';

type Props = {
  references: TitleReference[];
  details: UseQueryResult<CatalogTitle>[];
  /** Where the titles are saved, used in the confirmation ("Remover de Favoritos?"). */
  collectionName: string;
  onRemove: (reference: TitleReference) => void;
  /** Extra actions after "Remover" (e.g. reorder buttons). */
  renderExtra?: (reference: TitleReference) => ReactNode;
};

/**
 * One page of saved titles as rows. Removing asks first (design plan, P4); a title the catalog
 * cannot describe keeps a retry next to the remove action.
 */
export function ReferenceList({ references, details, collectionName, onRemove, renderExtra }: Props) {
  const [pending, setPending] = useState<{ reference: TitleReference; name: string } | null>(null);

  return (
    <View style={styles.list}>
      {references.map((reference, index) => {
        const title = details[index]?.data;
        const name = title?.title ?? 'este título';
        const remove = (
          <Button
            label="Remover"
            variant="quiet"
            size="sm"
            icon="trash"
            accessibilityLabel={`Remover ${name} de ${collectionName}`}
            onPress={() => setPending({ reference, name })}
          />
        );
        return title ? (
          <MediaTitleRow key={reference.titleId} title={title}>
            {remove}
            {renderExtra?.(reference)}
          </MediaTitleRow>
        ) : (
          <View key={reference.titleId} style={styles.unavailable}>
            {details[index]?.isPending ? (
              <View accessible accessibilityRole="progressbar" accessibilityLabel="Carregando título" style={styles.skeleton}>
                <Skeleton width={dimensions.rowPosterWidth} height={dimensions.rowPosterHeight} />
                <Skeleton width="60%" height={spacing.medium} />
              </View>
            ) : (
              <>
                <Text variant="bodySmall" tone="secondary">O catálogo não descreveu este título agora.</Text>
                <View style={styles.actions}>
                  <Button label="Tentar de novo" variant="secondary" size="sm" onPress={() => void details[index]?.refetch()} />
                  {remove}
                </View>
              </>
            )}
          </View>
        );
      })}
      <ConfirmDialog
        visible={pending !== null}
        title={`Remover de ${collectionName}?`}
        description={pending ? `${pending.name} sai de ${collectionName}. Você pode adicionar de novo na página do título.` : ''}
        confirmLabel="Remover"
        cancelLabel="Manter"
        destructive
        onCancel={() => setPending(null)}
        onConfirm={() => {
          if (pending) onRemove(pending.reference);
          setPending(null);
        }}
      />
    </View>
  );
}

const styles = StyleSheet.create({
  list: { gap: spacing.medium },
  unavailable: { gap: spacing.small },
  skeleton: { flexDirection: 'row', alignItems: 'center', gap: spacing.medium },
  actions: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.small },
});
