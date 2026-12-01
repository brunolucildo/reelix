import { useLocalSearchParams, useRouter } from 'expo-router';
import { type ComponentRef, useRef, useState } from 'react';
import { ScrollView, StyleSheet, View } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';

import { ScreenHeader } from '@/components/navigation/screen-header';
import { Button, EmptyState, ErrorState, Screen, Skeleton } from '@/components/ui';
import { isCatalogContentType, isCatalogProvider } from '@/features/catalog/route-params';
import { TitleHeader } from '@/features/catalog/components/title-header';
import { useCatalogTitle } from '@/features/catalog/hooks/use-catalog-title';
import { TitleCollectionActions } from '@/features/lists/components/title-collection-actions';
import { MovieReviews } from '@/features/ratings/components/movie-reviews';
import { RatingReviewSection } from '@/features/ratings/components/rating-review-section';
import { MovieWatchedAction } from '@/features/tracking/components/movie-watched-action';
import { SeriesSeasonsSection } from '@/features/tracking/components/series-seasons-section';
import { useViewerId } from '@/providers/auth-provider';
import { colors, dimensions, spacing } from '@/theme/tokens';

/**
 * Title detail. It keeps its own `ScrollView` (one of the three justified in the design plan §8):
 * a fixed composition whose "Marcar episódios" action scrolls to the seasons.
 */
export default function CatalogTitleScreen() {
  const router = useRouter();
  const insets = useSafeAreaInsets();
  const scroll = useRef<ComponentRef<typeof ScrollView>>(null);
  const [seasonsOffset, setSeasonsOffset] = useState(0);
  const viewerId = useViewerId();
  const params = useLocalSearchParams<{ provider?: string; contentType?: string; externalId?: string }>();
  const provider = isCatalogProvider(params.provider) ? params.provider : null;
  const contentType = isCatalogContentType(params.contentType) ? params.contentType : null;
  const externalId = typeof params.externalId === 'string' ? params.externalId : null;
  const details = useCatalogTitle(provider, contentType, externalId);

  if (!provider || !contentType || !externalId) {
    return (
      <Screen>
        <ScreenHeader title="Título" back />
        <EmptyState
          brand
          title="Este endereço não leva a um título"
          description="O link pode estar incompleto. Busque o título pelo nome."
          action={{ label: 'Buscar títulos', onPress: () => router.navigate('/search') }}
        />
      </Screen>
    );
  }

  if (details.isPending) {
    return (
      <Screen edges={['left', 'right', 'bottom']}>
        <View accessible accessibilityRole="progressbar" accessibilityLabel="Carregando o título" accessibilityLiveRegion="polite" style={styles.loading}>
          <Skeleton height={dimensions.heroHeight + insets.top} radius="extraSmall" style={styles.heroSkeleton} />
          <Skeleton width="70%" height={spacing.extraLarge} />
          <Skeleton width="45%" height={spacing.medium} />
          <Skeleton height={dimensions.controlHeight} radius="medium" />
        </View>
      </Screen>
    );
  }

  if (details.isError || !details.data) {
    return (
      <Screen>
        <ScreenHeader title="Título" back />
        <ErrorState
          message="Não deu para abrir este título. Verifique a conexão e tente de novo."
          onRetry={() => void details.refetch()}
          retrying={details.isRefetching}
        />
      </Screen>
    );
  }

  const title = details.data;
  const isMovie = title.contentType === 'movie';

  return (
    <ScrollView ref={scroll} style={styles.screen} contentContainerStyle={[styles.content, { paddingBottom: insets.bottom + spacing.extraLarge }]}>
      <TitleHeader
        title={title}
        primaryAction={isMovie ? (
          <MovieWatchedAction titleId={title.id} title={title.title} />
        ) : (
          <Button
            label="Marcar episódios"
            icon="eye"
            accessibilityHint="Vai para as temporadas desta série"
            onPress={() => scroll.current?.scrollTo({ y: seasonsOffset, animated: true })}
          />
        )}
        secondaryActions={<TitleCollectionActions key={title.id} title={title} />}
      />
      {isMovie ? <MovieReviews titleId={title.id} /> : null}
      {!isMovie ? (
        <SeriesSeasonsSection title={title} onLayout={(event) => setSeasonsOffset(event.nativeEvent.layout.y)} />
      ) : null}
      {!isMovie ? (
        <RatingReviewSection key={`${title.contentType}:${title.id}:${viewerId}`} targetId={title.id} targetType={title.contentType} />
      ) : null}
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  screen: { flex: 1, backgroundColor: colors.background },
  content: { gap: spacing.large, padding: spacing.medium },
  loading: { gap: spacing.medium },
  heroSkeleton: { marginHorizontal: -spacing.medium, marginTop: -spacing.medium },
});
