import { StyleSheet, View } from 'react-native';

import { SectionState } from '@/components/feedback/section-state';
import { Button, Carousel, SectionHeader, Skeleton } from '@/components/ui';
import type { CatalogDiscoveryCategory } from '@/features/catalog/api/catalog-api';
import { TitlePosterCard } from '@/features/catalog/components/title-poster-card';
import { useDiscoveryFeed } from '@/features/home/hooks/use-discovery-feed';
import { dimensions, spacing } from '@/theme/tokens';

type Props = {
  title: string;
  type: 'movie' | 'series';
  category: CatalogDiscoveryCategory;
  genreIds?: number[];
};

/** A discovery carousel from the catalog, loading more as it scrolls. */
export function DiscoveryFeedSection({ title, type, category, genreIds = [] }: Props) {
  const { feed, items } = useDiscoveryFeed(title, type, category, genreIds);

  return (
    <View style={styles.section}>
      <SectionHeader title={title} />
      <SectionState
        loading={feed.isPending}
        loadingLabel={`Carregando ${title}`}
        error={feed.isError && items.length === 0 ? {
          message: `Não deu para carregar ${title}. Verifique a conexão e tente de novo.`,
          onRetry: () => void feed.refetch(),
          retrying: feed.isRefetching,
        } : null}
        empty={items.length === 0 ? { title: 'Nada por aqui agora', description: 'O catálogo não trouxe títulos para esta seção. Volte mais tarde.' } : null}
      >
        <Carousel
          data={items}
          keyExtractor={(item) => item.id}
          renderItem={({ item }) => <TitlePosterCard title={item} />}
          accessibilityLabel={title}
          onEndReached={() => {
            if (feed.hasNextPage && !feed.isFetching && !feed.isFetchNextPageError) {
              void feed.fetchNextPage({ cancelRefetch: false });
            }
          }}
          footer={feed.isFetchingNextPage ? (
            <Skeleton width={dimensions.posterWidth} height={dimensions.posterHeight} />
          ) : feed.isFetchNextPageError ? (
            <View style={styles.footer}>
              <Button
                label="Carregar mais"
                variant="secondary"
                size="sm"
                accessibilityLabel={`Carregar mais títulos de ${title}`}
                onPress={() => void feed.fetchNextPage({ cancelRefetch: false })}
              />
            </View>
          ) : null}
        />
      </SectionState>
    </View>
  );
}

const styles = StyleSheet.create({
  section: { gap: spacing.small },
  footer: { width: dimensions.posterWidth, height: dimensions.posterHeight, justifyContent: 'center' },
});
