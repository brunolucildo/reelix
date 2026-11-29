import { useRouter } from 'expo-router';
import { StyleSheet, View } from 'react-native';

import { SectionState } from '@/components/feedback/section-state';
import { Carousel, SectionHeader } from '@/components/ui';
import { TitlePosterCard } from '@/features/catalog/components/title-poster-card';
import { useHomeCollection } from '@/features/lists/hooks/use-home-collection';
import { spacing } from '@/theme/tokens';

type Props = {
  type: 'movie' | 'series';
  title: string;
  collection?: 'favorites' | 'watchlist';
};

/** Favorites or "Quero assistir" of one type, linking to the full list in Minha Lista. */
export function FavoriteTitleSection({ type, title, collection = 'favorites' }: Props) {
  const router = useRouter();
  const isWatchlist = collection === 'watchlist';
  const { favorites, references, items, isLoadingDetails } = useHomeCollection(collection, type);
  const kind = type === 'movie' ? 'filmes' : 'séries';

  return (
    <View style={styles.section}>
      <SectionHeader
        title={title}
        action={references.length > 0 ? {
          label: 'Ver tudo',
          onPress: () => router.navigate({ pathname: '/lists', params: { section: isWatchlist ? 'watchlist' : 'favorites' } }),
        } : undefined}
      />
      <SectionState
        loading={favorites.isPending || (references.length > 0 && items.length === 0 && isLoadingDetails)}
        loadingLabel={`Carregando ${title}`}
        error={favorites.isError ? {
          message: `Não deu para carregar ${title}. Verifique a conexão e tente de novo.`,
          onRetry: () => void favorites.refetch(),
          retrying: favorites.isRefetching,
        } : null}
        empty={references.length === 0 ? {
          title: isWatchlist ? `Nenhum ${type === 'movie' ? 'filme' : 'título'} em Quero assistir` : `Nenhum favorito entre ${kind}`,
          description: isWatchlist
            ? 'Toque em "Quero assistir" na página de um título para guardá-lo aqui.'
            : 'Toque no coração na página de um título para guardá-lo aqui.',
        } : null}
      >
        <Carousel
          data={items}
          keyExtractor={(item) => item.id}
          renderItem={({ item }) => <TitlePosterCard title={item} />}
          accessibilityLabel={title}
        />
      </SectionState>
    </View>
  );
}

const styles = StyleSheet.create({
  section: { gap: spacing.small },
});
