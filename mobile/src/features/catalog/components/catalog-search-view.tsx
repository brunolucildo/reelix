import { useLocalSearchParams, useRouter } from 'expo-router';
import { useState } from 'react';
import { FlatList, StyleSheet, View } from 'react-native';

import { SectionState } from '@/components/feedback/section-state';
import { ScreenHeader } from '@/components/navigation/screen-header';
import { Button, EmptyState, Input, Screen, SegmentedControl, Text } from '@/components/ui';
import { MediaTitleRow } from '@/features/catalog/components/media-title-row';
import { useCatalogSearch } from '@/features/catalog/hooks/use-catalog-search';
import { spacing } from '@/theme/tokens';

type ContentType = 'movie' | 'series';

const MAX_QUERY = 200;

/**
 * Buscar: the term and the type live in the route (`/search?query=…&type=…`), so going back to
 * the tab keeps the search; results are a virtualized list of title rows.
 */
export function CatalogSearchView() {
  const router = useRouter();
  const params = useLocalSearchParams<{ query?: string; type?: string }>();
  const type: ContentType = params.type === 'series' ? 'series' : 'movie';
  const submittedQuery = (params.query ?? '').trim();
  const [searchText, setSearchText] = useState(submittedQuery);
  const [validationMessage, setValidationMessage] = useState<string | null>(null);
  const results = useCatalogSearch(type, submittedQuery);

  const submit = () => {
    const query = searchText.trim();
    if (query.length === 0 || query.length > MAX_QUERY) {
      setValidationMessage(`Digite de 1 a ${MAX_QUERY} caracteres para buscar.`);
      return;
    }
    setValidationMessage(null);
    router.setParams({ query, type });
  };

  const header = (
    <View style={styles.header}>
      <ScreenHeader brand title="Buscar" />
      <SegmentedControl
        accessibilityLabel="Tipo de título"
        options={[
          { value: 'movie', label: 'Filmes' },
          { value: 'series', label: 'Séries' },
        ]}
        value={type}
        onChange={(next) => router.setParams({ type: next, query: submittedQuery || undefined })}
      />
      <View style={styles.searchRow}>
        <View style={styles.input}>
          <Input
            hideLabel
            label={type === 'movie' ? 'Nome do filme' : 'Nome da série'}
            value={searchText}
            onChangeText={(value) => {
              setSearchText(value);
              if (validationMessage) setValidationMessage(null);
            }}
            onSubmitEditing={submit}
            error={validationMessage}
            placeholder={type === 'movie' ? 'Nome do filme' : 'Nome da série'}
            inputMode="search"
            autoCapitalize="none"
            autoCorrect={false}
            returnKeyType="search"
            maxLength={MAX_QUERY}
          />
        </View>
        <Button label="Buscar" fullWidth={false} onPress={submit} />
      </View>
      {submittedQuery.length === 0 ? (
        <EmptyState
          brand
          title="Busque pelo nome"
          description={type === 'movie'
            ? 'Digite o título em português ou o original. Ex.: Duna, Oppenheimer.'
            : 'Digite o título em português ou o original. Ex.: Ruptura, The Bear.'}
        />
      ) : (
        <SectionState
          loading={results.isPending}
          skeleton="rows"
          loadingLabel={`Buscando "${submittedQuery}"`}
          error={results.isError ? {
            message: 'A busca não respondeu. Verifique a conexão e tente de novo.',
            onRetry: () => void results.refetch(),
            retrying: results.isRefetching,
          } : null}
          empty={results.data?.length === 0 ? {
            brand: true,
            title: `Nenhum título para "${submittedQuery}"`,
            description: `Confira a grafia, busque pelo título original ou troque para ${type === 'movie' ? 'Séries' : 'Filmes'}.`,
          } : null}
        />
      )}
    </View>
  );

  const items = submittedQuery.length > 0 && results.data ? results.data : [];

  return (
    <Screen scroll="none">
      <FlatList
        data={items}
        keyExtractor={(item) => item.id}
        renderItem={({ item }) => <MediaTitleRow title={item} />}
        ListHeaderComponent={header}
        ListFooterComponent={items.length > 0 ? (
          <Text variant="caption" tone="secondary" style={styles.footer} accessibilityLiveRegion="polite">
            {items.length === 1 ? '1 título encontrado.' : `${items.length} títulos encontrados.`}
          </Text>
        ) : undefined}
        contentContainerStyle={styles.list}
        keyboardShouldPersistTaps="handled"
      />
    </Screen>
  );
}

const styles = StyleSheet.create({
  header: { gap: spacing.medium, paddingBottom: spacing.medium },
  searchRow: { flexDirection: 'row', alignItems: 'flex-start', gap: spacing.small },
  input: { flex: 1 },
  list: { gap: spacing.medium },
  footer: { paddingVertical: spacing.medium },
});
