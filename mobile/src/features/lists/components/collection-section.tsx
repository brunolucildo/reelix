import { View } from 'react-native';

import { SectionState } from '@/components/feedback/section-state';
import { Button, Pagination, Text } from '@/components/ui';
import { listsStyles as styles } from '@/features/lists/components/lists-styles';
import { ReferenceList } from '@/features/lists/components/reference-list';
import type { ListMutations } from '@/features/lists/hooks/use-list-mutations';
import type { ListsScreenState } from '@/features/lists/hooks/use-lists-screen';

type Props = {
  screen: ListsScreenState;
  mutations: ListMutations;
};

/** Favoritos or Quero assistir: count, order (Quero assistir), one page of rows and the pager. */
export function CollectionSection({ screen, mutations }: Props) {
  const { section, oldestFirst, collection, titleDetails } = screen;
  const isFavorites = section === 'favorites';
  const name = isFavorites ? 'Favoritos' : 'Quero assistir';
  const data = collection.data;

  return (
    <View style={styles.section}>
      {data && data.totalCount > 0 ? (
        <View style={styles.toolbar}>
          <Text variant="bodySmall" tone="secondary" numeric>
            {data.totalCount === 1 ? '1 título' : `${data.totalCount} títulos`}
          </Text>
          {!isFavorites ? (
            <Button
              size="sm"
              variant="quiet"
              fullWidth={false}
              label={oldestFirst ? 'Mais antigos primeiro' : 'Mais recentes primeiro'}
              accessibilityHint="Inverte a ordem da lista"
              onPress={screen.toggleOrder}
            />
          ) : null}
        </View>
      ) : null}
      <SectionState
        loading={collection.isPending}
        skeleton="rows"
        loadingLabel={`Carregando ${name}`}
        error={collection.isError ? {
          message: `Não deu para carregar ${name}. Verifique a conexão e tente de novo.`,
          onRetry: () => void collection.refetch(),
          retrying: collection.isRefetching,
        } : null}
        empty={data?.items.length === 0 ? {
          brand: true,
          title: isFavorites ? 'Nenhum favorito ainda' : 'Nada guardado para assistir',
          description: isFavorites
            ? 'Toque no coração na página de um título, ou busque abaixo, para guardá-lo aqui.'
            : 'Toque em "Quero assistir" na página de um título, ou busque abaixo, para guardá-lo aqui.',
        } : null}
      >
        <ReferenceList
          references={data?.items ?? []}
          details={titleDetails}
          collectionName={name}
          onRemove={(reference) => void (isFavorites
            ? mutations.removeFavorite(reference.titleId)
            : mutations.removeFromWatchlist(reference.titleId))}
        />
        {data ? <Pagination page={data.page} pageSize={data.pageSize} totalCount={data.totalCount} onChange={screen.setPage} /> : null}
      </SectionState>
    </View>
  );
}
