import { StyleSheet, Text, View } from 'react-native';

import { SectionState } from '@/components/feedback/section-state';

import { Chip } from '@/components/ui/chip';
import { SegmentedControl } from '@/components/ui/segmented-control';
import { onboardingStyles as shared } from '@/features/onboarding/components/onboarding-styles';
import { MAX_GENRES } from '@/features/onboarding/schemas';
import type { OnboardingFlowState } from '@/features/onboarding/hooks/use-onboarding-flow';
import { spacing } from '@/theme/tokens';

/** Step "genres": pick up to 20 genres for movies and for series. */
export function GenresStep({ flow }: { flow: OnboardingFlowState }) {
  const { genreType, genres, selectedGenres } = flow;

  return (
    <View style={shared.section}>
      <Text accessibilityRole="header" style={shared.title}>Que tipo de história te prende?</Text>
      <SegmentedControl
        kind="radio"
        appearance="segment"
        accessibilityLabel="Tipo de conteúdo"
        options={[
          { value: 'movie', label: 'Filmes' },
          { value: 'series', label: 'Séries' },
        ]}
        value={genreType}
        onChange={flow.setGenreType}
        style={styles.segmented}
      />
      <Text style={shared.selectedCount}>
        {selectedGenres.length} de {MAX_GENRES} gêneros selecionados
      </Text>
      {genres.isPending || genres.isError ? (
        <SectionState
          loading={genres.isPending}
          loadingLabel="Carregando gêneros"
          skeleton="block"
          error={genres.isError ? { message: 'Não foi possível carregar os gêneros.', onRetry: () => void genres.refetch(), retrying: genres.isFetching } : null}
        />
      ) : (
        <View style={styles.grid}>
          {genres.data?.map((genre) => (
            <Chip
              key={genre.id}
              label={genre.name}
              selected={selectedGenres.includes(genre.id)}
              disabled={!selectedGenres.includes(genre.id) && selectedGenres.length >= MAX_GENRES}
              onPress={() => flow.toggleGenre(genre)}
            />
          ))}
        </View>
      )}
    </View>
  );
}

const styles = StyleSheet.create({
  segmented: {
    marginTop: spacing.extraSmall,
  },
  grid: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: spacing.small,
  },
});
