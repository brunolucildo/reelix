import { useState } from 'react';
import { StyleSheet, View } from 'react-native';

import { SectionState } from '@/components/feedback/section-state';
import { Button, Input } from '@/components/ui';
import { MediaTitleRow } from '@/features/catalog/components/media-title-row';
import type { ListMutations } from '@/features/lists/hooks/use-list-mutations';
import { useListsCatalogSearch } from '@/features/lists/hooks/use-lists-search';
import { spacing } from '@/theme/tokens';

type Props = {
  mutations: ListMutations;
  /** Selected private list; "Adicionar à lista" shows only while Listas is open. */
  activeListId: string | null;
  showAddToList: boolean;
};

/** Search the catalog from Minha Lista and save results to favorites, Quero assistir or the open list. */
export function CatalogSearchSection({ mutations, activeListId, showAddToList }: Props) {
  const [text, setText] = useState('');
  const { search, statuses, statusByTitleId } = useListsCatalogSearch(text);
  const query = text.trim();

  return (
    <View style={styles.container}>
      <Input
        hideLabel
        label="Buscar filmes e séries para adicionar"
        onChangeText={setText}
        placeholder="Nome de um filme ou série"
        value={text}
        inputMode="search"
        autoCapitalize="none"
        autoCorrect={false}
        returnKeyType="search"
      />
      {query.length >= 2 ? (
        <SectionState
          loading={search.isPending}
          skeleton="rows"
          loadingLabel={`Buscando "${query}"`}
          error={search.isError ? { message: 'A busca não respondeu. Tente de novo.', onRetry: () => void search.refetch() } : null}
          empty={search.data?.length === 0 ? { title: `Nenhum título para "${query}"`, description: 'Confira a grafia ou busque pelo título original.' } : null}
        >
          <View style={styles.results}>
            {statuses.isError ? (
              <Button label="Tentar conferir o que já está salvo" variant="secondary" size="sm" onPress={() => void statuses.refetch()} />
            ) : null}
            {search.data?.map((title) => {
              const status = statusByTitleId.get(title.id);
              return (
                <MediaTitleRow key={title.id} title={title}>
                  <Button
                    size="sm"
                    variant={status?.isFavorite ? 'secondary' : 'quiet'}
                    icon="favorites"
                    label={status?.isFavorite ? 'Favorito' : 'Favoritar'}
                    accessibilityLabel={status?.isFavorite ? `Remover ${title.title} dos favoritos` : `Favoritar ${title.title}`}
                    onPress={() => void (status?.isFavorite ? mutations.removeFavorite(title.id) : mutations.addFavorite(title))}
                  />
                  <Button
                    size="sm"
                    variant={status?.isInWatchlist ? 'secondary' : 'quiet'}
                    icon="clock"
                    label={status?.isInWatchlist ? 'Em Quero assistir' : 'Quero assistir'}
                    accessibilityLabel={status?.isInWatchlist ? `Remover ${title.title} de Quero assistir` : `Adicionar ${title.title} a Quero assistir`}
                    onPress={() => void (status?.isInWatchlist ? mutations.removeFromWatchlist(title.id) : mutations.addToWatchlist(title))}
                  />
                  {showAddToList && activeListId ? (
                    <Button
                      size="sm"
                      variant="quiet"
                      icon="list-add"
                      label="Adicionar à lista"
                      accessibilityLabel={`Adicionar ${title.title} à lista aberta`}
                      onPress={() => void mutations.addToList(activeListId, title)}
                    />
                  ) : null}
                </MediaTitleRow>
              );
            })}
          </View>
        </SectionState>
      ) : null}
    </View>
  );
}

const styles = StyleSheet.create({
  container: { gap: spacing.medium },
  results: { gap: spacing.medium },
});
