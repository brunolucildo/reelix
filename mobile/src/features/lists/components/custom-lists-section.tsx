import { Pressable, StyleSheet, View } from 'react-native';

import { SectionState } from '@/components/feedback/section-state';
import { Button, Icon, IconAction, Pagination, SectionHeader, Text } from '@/components/ui';
import { listsStyles as shared } from '@/features/lists/components/lists-styles';
import { ReferenceList } from '@/features/lists/components/reference-list';
import type { ListDialogController } from '@/features/lists/hooks/use-list-dialog';
import type { ListMutations } from '@/features/lists/hooks/use-list-mutations';
import type { ListsScreenState } from '@/features/lists/hooks/use-lists-screen';
import { borderWidths, colors, dimensions, spacing } from '@/theme/tokens';

type Props = {
  screen: ListsScreenState;
  mutations: ListMutations;
  dialog: ListDialogController;
};

/** Listas: the caller's private lists as rows; the selected one shows its titles below. */
export function CustomListsSection({ screen, mutations, dialog }: Props) {
  const { customLists, selectedList, activeListId, listPage, titleDetails } = screen;
  const lists = customLists.data?.items ?? [];
  const visibleLists = selectedList.data && !lists.some((list) => list.id === selectedList.data.list.id)
    ? [selectedList.data.list, ...lists]
    : lists;
  const selectedData = selectedList.data;

  return (
    <View style={shared.section}>
      <Button label="Nova lista" variant="secondary" icon="list-add" onPress={() => dialog.openForm(null)} />
      <SectionState
        loading={customLists.isPending}
        skeleton="rows"
        loadingLabel="Carregando suas listas"
        error={customLists.isError ? {
          message: 'Não deu para carregar suas listas. Tente de novo.',
          onRetry: () => void customLists.refetch(),
          retrying: customLists.isRefetching,
        } : null}
        empty={visibleLists.length === 0 && listPage === 1 ? {
          brand: true,
          title: 'Nenhuma lista ainda',
          description: 'Crie uma lista para juntar títulos por tema, como "Para o fim de semana".',
          action: { label: 'Criar lista', onPress: () => dialog.openForm(null) },
        } : null}
      >
        <View accessibilityRole="radiogroup" accessibilityLabel="Suas listas">
          {visibleLists.map((summary) => {
            const list = summary.id === activeListId && selectedData ? selectedData.list : summary;
            const isActive = list.id === activeListId;
            const count = list.totalCount === 1 ? '1 título' : `${list.totalCount} títulos`;
            return (
              <View key={list.id} style={[styles.row, isActive && styles.active]}>
                <Pressable
                  accessibilityRole="radio"
                  accessibilityLabel={`${list.name}, ${count}, privada`}
                  accessibilityState={{ checked: isActive, selected: isActive }}
                  aria-checked={isActive}
                  onPress={() => screen.selectList(list.id)}
                  style={styles.select}
                >
                  <Text variant="body" weight={isActive ? 'semiBold' : 'medium'}>{list.name}</Text>
                  <Text variant="caption" tone="secondary" numeric>{count}, privada</Text>
                  {list.description ? <Text variant="caption" tone="secondary" numberOfLines={2}>{list.description}</Text> : null}
                </Pressable>
                <IconAction label={`Opções da lista ${list.name}`} onPress={() => dialog.openMenu(list)}>
                  <Icon name="more" />
                </IconAction>
              </View>
            );
          })}
          {customLists.data ? (
            <Pagination page={listPage} pageSize={customLists.data.pageSize} totalCount={customLists.data.totalCount} onChange={screen.changeListPage} />
          ) : null}
        </View>
      </SectionState>

      {activeListId ? (
        <View style={shared.section}>
          <SectionHeader title={selectedData ? `Títulos de ${selectedData.list.name}` : 'Títulos da lista'} />
          <SectionState
            loading={selectedList.isPending}
            skeleton="rows"
            loadingLabel="Carregando os títulos da lista"
            error={selectedList.isError ? {
              message: 'Não deu para carregar os títulos da lista. Tente de novo.',
              onRetry: () => void selectedList.refetch(),
              retrying: selectedList.isRefetching,
            } : null}
            empty={selectedData?.titles.items.length === 0 ? {
              title: 'Esta lista está vazia',
              description: 'Busque um título abaixo e adicione à lista.',
            } : null}
          >
            <ReferenceList
              references={selectedData?.titles.items ?? []}
              details={titleDetails}
              collectionName={selectedData?.list.name ?? 'a lista'}
              onRemove={(reference) => void mutations.removeFromList(activeListId, reference.titleId)}
              renderExtra={(reference) => (
                <>
                  <Button
                    label="Subir"
                    variant="quiet"
                    size="sm"
                    icon="arrow-up"
                    disabled={reference.position === 0}
                    accessibilityLabel="Mover para cima na lista"
                    onPress={() => void mutations.moveInList(activeListId, reference.titleId, -1)}
                  />
                  <Button
                    label="Descer"
                    variant="quiet"
                    size="sm"
                    icon="arrow-down"
                    disabled={reference.position === (selectedData?.list.totalCount ?? 0) - 1}
                    accessibilityLabel="Mover para baixo na lista"
                    onPress={() => void mutations.moveInList(activeListId, reference.titleId, 1)}
                  />
                </>
              )}
            />
            {selectedData ? (
              <Pagination page={selectedData.titles.page} pageSize={selectedData.titles.pageSize} totalCount={selectedData.titles.totalCount} onChange={screen.setPage} />
            ) : null}
          </SectionState>
        </View>
      ) : null}
    </View>
  );
}

const styles = StyleSheet.create({
  row: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: spacing.small,
    paddingVertical: spacing.small,
    borderBottomWidth: borderWidths.thin,
    borderBottomColor: colors.border,
  },
  active: { backgroundColor: colors.brandSurface },
  select: { flex: 1, minHeight: dimensions.minimumTouchTarget, justifyContent: 'center', gap: spacing.extraSmall / 2, paddingHorizontal: spacing.small },
});
