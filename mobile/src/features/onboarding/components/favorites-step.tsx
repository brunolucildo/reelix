import { ActivityIndicator, Pressable, StyleSheet, Text, View } from 'react-native';

import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';

import { onboardingStyles as shared } from '@/features/onboarding/components/onboarding-styles';
import { TitleResult } from '@/features/onboarding/components/title-result';
import { MAX_FAVORITES } from '@/features/onboarding/schemas';
import type { OnboardingFlowState } from '@/features/onboarding/hooks/use-onboarding-flow';
import { colors, spacing } from '@/theme/tokens';

/** Steps "favoriteMovies" and "favoriteSeries": search the catalog and pick up to 10 titles (optional). */
export function FavoritesStep({ flow }: { flow: OnboardingFlowState }) {
  const { favoriteType, search, searchText, submittedSearch, favoriteIds, isBusy } = flow;
  const canSearch = searchText.trim().length >= 2 && !search.isFetching;

  return (
    <View style={shared.section}>
      <Text style={shared.eyebrow}>{favoriteType === 'movie' ? 'FILMES' : 'SÉRIES'}</Text>
      <Text accessibilityRole="header" style={shared.title}>
        {favoriteType === 'movie' ? 'Quais filmes você ama?' : 'Quais séries você acompanha?'}
      </Text>
      <Text style={shared.secondaryText}>Escolha até {MAX_FAVORITES}. Esta etapa é opcional.</Text>
      <View style={styles.searchRow}>
        <Input
          hideLabel
          label={`Buscar ${favoriteType === 'movie' ? 'filmes' : 'séries'}`}
          autoCapitalize="sentences"
          onChangeText={flow.setSearchText}
          onSubmitEditing={flow.submitSearch}
          placeholder="Buscar no catálogo"
          returnKeyType="search"
          style={styles.searchInput}
          value={searchText}
        />
        <Button label="Buscar" fullWidth={false} disabled={!canSearch} onPress={flow.submitSearch} />
      </View>
      {search.isFetching ? (
        <View accessibilityLiveRegion="polite" style={styles.loadingRow}>
          <ActivityIndicator color={colors.brand} />
          <Text style={shared.emptyText}>Buscando no catálogo...</Text>
        </View>
      ) : null}
      {submittedSearch.trim().length < 2 ? (
        <Text style={shared.emptyText}>Digite ao menos 2 caracteres para buscar no catálogo.</Text>
      ) : null}
      {search.data?.length === 0 && !search.isFetching ? (
        <Text style={shared.emptyText}>Nenhum título encontrado.</Text>
      ) : null}
      <View style={styles.titleList}>
        {search.data?.map((title) => (
          <TitleResult
            key={title.id}
            title={title}
            selected={favoriteIds.includes(title.id)}
            onPress={() => flow.toggleFavorite(title)}
          />
        ))}
      </View>
      {favoriteIds.length > 0 ? (
        <>
          <Text style={shared.selectedCount}>{favoriteIds.length} de {MAX_FAVORITES} selecionados</Text>
          <Pressable
            accessibilityRole="button"
            disabled={isBusy}
            onPress={flow.clearFavorites}
            style={({ pressed }) => [shared.skipButton, pressed ? shared.pressed : null]}
          >
            <Text style={shared.skipLabel}>Remover seleções desta etapa</Text>
          </Pressable>
        </>
      ) : null}
    </View>
  );
}

const styles = StyleSheet.create({
  searchRow: {
    flexDirection: 'row',
    gap: spacing.small,
  },
  searchInput: {
    flex: 1,
  },
  loadingRow: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: spacing.small,
  },
  titleList: {
    gap: spacing.small,
  },
});
