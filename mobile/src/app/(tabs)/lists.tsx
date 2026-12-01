import { useLocalSearchParams, useRouter } from 'expo-router';
import { StyleSheet, View } from 'react-native';

import { ScreenHeader } from '@/components/navigation/screen-header';
import { Button, Screen, SectionHeader, SegmentedControl, Text } from '@/components/ui';
import { CatalogSearchSection } from '@/features/lists/components/catalog-search-section';
import { CollectionSection } from '@/features/lists/components/collection-section';
import { CustomListsSection } from '@/features/lists/components/custom-lists-section';
import { ListDialog } from '@/features/lists/components/list-dialog';
import { useListDialog } from '@/features/lists/hooks/use-list-dialog';
import { useListMutations } from '@/features/lists/hooks/use-list-mutations';
import { useListsScreen } from '@/features/lists/hooks/use-lists-screen';
import { TrackedSeriesListSection } from '@/features/tracking/components/tracked-series-list-section';
import { spacing } from '@/theme/tokens';
import { useState } from 'react';

/**
 * Minha Lista: what is in progress (Acompanhando, the default), what to watch, favorites and the
 * caller's lists. Each segment is paginated (≤ 20 per page), so it renders one page of rows.
 */
export default function ListsScreen() {
  const router = useRouter();
  const params = useLocalSearchParams<{ section?: string }>();
  const screen = useListsScreen(params.section);
  const mutations = useListMutations();
  const dialog = useListDialog();
  const [trackingPage, setTrackingPage] = useState(1);
  const { section, changeSection } = screen;

  return (
    <Screen gap="large">
      <ScreenHeader brand title="Minha Lista" />
      <SegmentedControl
        accessibilityLabel="Seções de Minha Lista"
        scrollable
        options={[
          { value: 'tracking', label: 'Acompanhando' },
          { value: 'watchlist', label: 'Quero assistir' },
          { value: 'favorites', label: 'Favoritos' },
          { value: 'lists', label: 'Listas' },
        ]}
        value={section}
        onChange={changeSection}
      />
      {mutations.successMessage ? (
        <Text variant="bodySmall" weight="semiBold" accessibilityLiveRegion="polite">
          {mutations.successMessage}
        </Text>
      ) : null}
      {section === 'tracking' ? (
        <View style={styles.section}>
          <TrackedSeriesListSection brandEmpty page={trackingPage} onPageChange={setTrackingPage} />
          <Button label="Registrar e ver histórico" variant="secondary" icon="clock" onPress={() => router.push('/tracking')} />
        </View>
      ) : (
        <>
          {section === 'lists' ? (
            <CustomListsSection screen={screen} mutations={mutations} dialog={dialog} />
          ) : (
            <CollectionSection screen={screen} mutations={mutations} />
          )}
          <View style={styles.section}>
            <SectionHeader title={section === 'lists' ? 'Adicionar à lista' : section === 'watchlist' ? 'Adicionar a Quero assistir' : 'Adicionar aos favoritos'} />
            <CatalogSearchSection mutations={mutations} activeListId={screen.activeListId} showAddToList={section === 'lists'} />
          </View>
          <ListDialog dialog={dialog} mutations={mutations} onListSaved={screen.showList} onListDeleted={screen.resetAfterDelete} />
        </>
      )}
    </Screen>
  );
}

const styles = StyleSheet.create({
  section: { gap: spacing.medium },
});
