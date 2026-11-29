import { useState } from 'react';
import { ScrollView, StyleSheet, Text, View } from 'react-native';

import { TitlePosterCard } from '@/features/catalog/components/title-poster-card';
import { BackButton } from '@/components/navigation/back-button';
import { Button } from '@/components/ui/button';
import { ErrorState } from '@/components/ui/error-state';
import { Input } from '@/components/ui/input';
import { LoadingState } from '@/components/ui/loading-state';
import { SegmentedControl } from '@/components/ui/segmented-control';
import { useCatalogSearch } from '@/features/catalog/hooks/use-catalog-search';
import { colors, dimensions, fontFamily, spacing, typography } from '@/theme/tokens';

type ContentType = 'movie' | 'series';

export function CatalogSearchView() {
  const [type, setType] = useState<ContentType>('movie');
  const [searchText, setSearchText] = useState('');
  const [submittedQuery, setSubmittedQuery] = useState('');
  const [validationMessage, setValidationMessage] = useState<string | null>(null);

  const results = useCatalogSearch(type, submittedQuery);

  const submitSearch = () => {
    const query = searchText.trim();
    if (query.length === 0 || query.length > 200) {
      setValidationMessage('Digite um termo de até 200 caracteres.');
      return;
    }

    setValidationMessage(null);
    setSubmittedQuery(query);
  };

  return (
    <ScrollView contentContainerStyle={styles.content} keyboardShouldPersistTaps="handled">
      <BackButton />
      <Text accessibilityRole="header" style={styles.heading}>Pesquisar catálogo</Text>

      <SegmentedControl
        accessibilityLabel="Tipo de conteúdo"
        options={[
          { value: 'movie', label: 'Filmes' },
          { value: 'series', label: 'Séries' },
        ]}
        value={type}
        onChange={(contentType) => {
          setType(contentType);
          setSubmittedQuery('');
        }}
      />

      <View style={styles.searchRow}>
        <Input
          hideLabel
          label="Nome do filme ou série"
          error={validationMessage}
          onChangeText={setSearchText}
          onSubmitEditing={submitSearch}
          placeholder="Título para pesquisar"
          returnKeyType="search"
          style={styles.input}
          value={searchText}
        />
        <Button label="Buscar" fullWidth={false} onPress={submitSearch} />
      </View>

      {submittedQuery.length === 0 ? (
        <Text style={styles.status}>Pesquise filmes ou séries do catálogo.</Text>
      ) : results.isPending ? (
        <LoadingState label="Buscando títulos..." />
      ) : results.isError ? (
        <ErrorState
          message="A pesquisa não está disponível agora."
          retrying={results.isFetching}
          onRetry={() => void results.refetch()}
        />
      ) : results.data.length === 0 ? (
        <Text style={styles.status}>Nenhum título encontrado para essa pesquisa.</Text>
      ) : (
        <ScrollView
          contentContainerStyle={styles.results}
          horizontal
          showsHorizontalScrollIndicator={false}
        >
          {results.data.map((title) => <TitlePosterCard key={title.id} title={title} />)}
        </ScrollView>
      )}
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  content: {
    flexGrow: 1,
    gap: spacing.medium,
    padding: spacing.medium,
    paddingTop: spacing.large,
    backgroundColor: colors.background,
  },
  backButton: {
    minHeight: dimensions.minimumTouchTarget,
    alignSelf: 'flex-start',
    justifyContent: 'center',
    paddingHorizontal: spacing.small,
  },
  backText: {
    color: colors.brandSecondary,
    fontSize: typography.bodySmall,
    fontFamily: fontFamily.semiBold,
  },
  heading: {
    color: colors.textPrimary,
    fontSize: typography.title,
    fontFamily: fontFamily.bold,
  },
  searchRow: {
    flexDirection: 'row',
    alignItems: 'flex-start',
    gap: spacing.small,
  },
  input: {
    flex: 1,
  },
  status: {
    color: colors.textSecondary,
    fontSize: typography.bodySmall,
    fontFamily: fontFamily.regular,
  },
  results: {
    gap: spacing.medium,
    paddingEnd: spacing.medium,
    paddingTop: spacing.small,
  },
});
