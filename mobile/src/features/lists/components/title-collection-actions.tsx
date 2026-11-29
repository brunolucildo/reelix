import { useState } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';

import ClockIcon from '@/assets/brand/navigation-icons/clock.svg';
import FavoritesIcon from '@/assets/brand/navigation-icons/favorites.svg';
import ListIcon from '@/assets/brand/navigation-icons/list-add.svg';
import CheckIcon from '@/assets/brand/navigation-icons/check.svg';
import { IconAction } from '@/components/ui/icon-action';
import { LoadingState } from '@/components/ui/loading-state';
import { Input } from '@/components/ui/input';
import { ModalDialog } from '@/components/ui/modal-dialog';
import { Button } from '@/components/ui/button';
import type { CatalogTitle } from '@/features/catalog/api/catalog-api';
import { useTitleCollectionActions } from '@/features/lists/hooks/use-title-collection-actions';
import { borderWidths, colors, dimensions, fontFamily, spacing, typography, zIndices } from '@/theme/tokens';

const LIST_NAME_MAX = 80;

export function TitleCollectionActions({ title }: { title: CatalogTitle }) {
  const [listPickerVisible, setListPickerVisible] = useState(false);
  const [listName, setListName] = useState('');
  const {
    status, relation, lists, update, addToList, createList,
    feedback, setFeedback, addedLists, busy, listBusy,
  } = useTitleCollectionActions(title, listPickerVisible);

  return <>
    <View style={styles.actions}>
      {status.isError ? <IconAction label="Tentar carregar títulos salvos" onPress={() => void status.refetch()}><ClockIcon width={dimensions.iconSize} height={dimensions.iconSize} /></IconAction> : <>
        <IconAction label={relation?.isInWatchlist ? 'Remover de Quero assistir' : 'Adicionar a Quero assistir'} selected={relation?.isInWatchlist ?? false} disabled={busy} loading={status.isPending || (update.isPending && update.variables === 'watchlist')} onPress={() => update.mutate('watchlist')}><ClockIcon width={dimensions.iconSize} height={dimensions.iconSize} /></IconAction>
        <IconAction label={relation?.isFavorite ? 'Remover dos favoritos' : 'Adicionar aos favoritos'} selected={relation?.isFavorite ?? false} disabled={busy} loading={status.isPending || (update.isPending && update.variables === 'favorite')} onPress={() => update.mutate('favorite')}><FavoritesIcon width={dimensions.iconSize} height={dimensions.iconSize} /></IconAction>
      </>}
      <IconAction label="Adicionar à minha lista" onPress={() => { setFeedback(null); setListPickerVisible(true); }}><ListIcon width={dimensions.iconSize} height={dimensions.iconSize} /></IconAction>
    </View>
    <ModalDialog visible={listPickerVisible} title="Adicionar à minha lista" busy={listBusy} onClose={() => setListPickerVisible(false)}>
      {lists.isPending ? <LoadingState label="Carregando suas listas" /> : lists.isError ? <Button label="Tentar novamente" variant="secondary" onPress={() => void lists.refetch()} /> : (lists.data?.pages.flatMap((page) => page.items) ?? []).map((list) => <Pressable key={list.id} accessibilityRole="button" accessibilityLabel={`Adicionar ${title.title} à lista ${list.name}`} disabled={listBusy || addedLists.includes(list.id)} onPress={() => { setFeedback(null); addToList.mutate(list.id); }} style={styles.listRow}>
        <ListIcon width={dimensions.iconSize} height={dimensions.iconSize} />
        <Text style={styles.listName}>{list.name}</Text>
        {addedLists.includes(list.id) ? <CheckIcon width={dimensions.iconSize} height={dimensions.iconSize} /> : null}
      </Pressable>)}
      {lists.data?.pages[0]?.totalCount === 0 ? <Text style={styles.body}>Você ainda não tem listas. Crie uma em Minha Lista, na seção Listas.</Text> : null}
      {lists.hasNextPage ? <Button label="Mais listas" variant="secondary" loading={lists.isFetchingNextPage} onPress={() => void lists.fetchNextPage()} /> : null}
      <Text style={styles.heading}>Nova lista</Text>
      <Input hideLabel label="Nome da nova lista" placeholder="Nome da lista" value={listName} onChangeText={setListName} maxLength={LIST_NAME_MAX} editable={!listBusy} />
      <Button label="Criar e adicionar" disabled={!listName.trim() || listBusy} loading={createList.isPending} onPress={() => { setFeedback(null); createList.mutate(listName.trim(), { onSuccess: () => setListName('') }); }} />
      {feedback ? <Text accessibilityLiveRegion="polite" style={styles.success}>{feedback}</Text> : null}
    </ModalDialog>
  </>;
}

const styles = StyleSheet.create({
  actions: { flexDirection: 'row', gap: spacing.small, zIndex: zIndices.raised },
  listRow: { minHeight: dimensions.minimumTouchTarget, flexDirection: 'row', alignItems: 'center', gap: spacing.medium, borderBottomWidth: borderWidths.thin, borderBottomColor: colors.border, paddingVertical: spacing.small },
  listName: { flex: 1, color: colors.textPrimary, fontFamily: fontFamily.medium, fontSize: typography.body },
  body: { color: colors.textSecondary, fontFamily: fontFamily.regular, fontSize: typography.bodySmall },
  heading: { color: colors.textPrimary, fontFamily: fontFamily.bold, fontSize: typography.section },
  success: { color: colors.success, fontFamily: fontFamily.medium, fontSize: typography.bodySmall },
});