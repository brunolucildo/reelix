import { StyleSheet, View } from 'react-native';

import { SectionState } from '@/components/feedback/section-state';
import { Carousel, SectionHeader, Text } from '@/components/ui';
import { TitlePosterCard } from '@/features/catalog/components/title-poster-card';
import { useStartWatching } from '@/features/home/hooks/use-start-watching';
import { formatEpisodeCode } from '@/lib/format';
import { spacing } from '@/theme/tokens';

/** "Comece por aqui": favorite or saved series not started yet, with their first episode. */
export function StartWatchingSection() {
  const { favorites, watchlist, tracked, references, items, episodeSuggestions, isPending, hasError } = useStartWatching();
  const suggestionByTitle = new Map(items.map((item, index) => [item.id, episodeSuggestions[index]]));

  return (
    <View style={styles.section}>
      <SectionHeader title="Comece por aqui" />
      <SectionState
        loading={isPending}
        loadingLabel="Carregando séries para começar"
        error={hasError ? {
          message: 'Não deu para carregar as séries para começar. Tente de novo.',
          onRetry: () => {
            if (favorites.isError) void favorites.refetch();
            if (watchlist.isError) void watchlist.refetch();
            if (tracked.isError) void tracked.refetch();
          },
        } : null}
        empty={references.length === 0 ? {
          title: 'Nenhuma série guardada para começar',
          description: 'Favorite ou salve em Quero assistir uma série que você ainda não começou.',
        } : null}
      >
        <Carousel
          data={items}
          keyExtractor={(item) => item.id}
          accessibilityLabel="Séries para começar"
          renderItem={({ item }) => {
            const episode = suggestionByTitle.get(item.id)?.data;
            return (
              <TitlePosterCard title={item} detail={episode ? formatEpisodeCode(episode.seasonNumber, episode.episode.episodeNumber) : undefined}>
                {episode ? (
                  <Text variant="caption" tone="secondary" numberOfLines={1}>
                    {episode.episode.title}
                  </Text>
                ) : null}
              </TitlePosterCard>
            );
          }}
        />
      </SectionState>
    </View>
  );
}

const styles = StyleSheet.create({
  section: { gap: spacing.small },
});
