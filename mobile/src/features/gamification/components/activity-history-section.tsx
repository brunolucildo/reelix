import { StyleSheet, View } from 'react-native';

import { SectionState } from '@/components/feedback/section-state';
import { Pagination, Poster, SectionHeader, Text } from '@/components/ui';
import type { CatalogTitle } from '@/features/catalog/api/catalog-api';
import { gamificationStyles as shared } from '@/features/gamification/components/gamification-styles';
import type { useGamificationScreen } from '@/features/gamification/hooks/use-gamification-screen';
import { formatDateTimeMedium } from '@/lib/format';
import { borderWidths, colors, spacing } from '@/theme/tokens';

type Screen = ReturnType<typeof useGamificationScreen>;

type Props = {
  history: Screen['activityHistory'];
  groups: Screen['activityGroups'];
  titleById: Map<string, CatalogTitle>;
  page: number;
  onPageChange: (page: number) => void;
};

/**
 * "Atividade recente": the watched entries, newest first, one page at a time (spec 0033, R1), grouped
 * by month within the page, with posters when known.
 */
export function ActivityHistorySection({ history, groups, titleById, page, onPageChange }: Props) {
  return (
    <View style={shared.section}>
      <SectionHeader title="Atividade recente" />
      <SectionState
        loading={history.isPending}
        loadingLabel="Carregando atividade recente"
        skeleton="rows"
        error={history.isError && !history.data ? { message: 'Não foi possível carregar a atividade recente.', onRetry: () => void history.refetch(), retrying: history.isFetching } : null}
        empty={groups.length === 0 ? { title: 'Nada registrado ainda', description: 'Marque um filme ou episódio como assistido e ele aparece aqui.' } : null}
      >
        {groups.map((group) => (
          <View key={group.key} style={styles.group}>
            <Text accessibilityRole="header" variant="label" weight="semiBold" tone="secondary" style={styles.month}>{group.label}</Text>
            {group.items.map((item) => {
              const title = titleById.get(item.id);
              const kind = item.type === 'movie' ? 'Filme assistido' : 'Episódio assistido';
              return (
                <View key={item.id} style={styles.row}>
                  <Poster uri={title?.posterUrl} title={title?.title ?? kind} size="thumbnail" decorative />
                  <View style={styles.copy}>
                    <Text variant="bodySmall" weight="semiBold">{title?.title ?? kind}</Text>
                    <Text variant="caption" tone="secondary">
                      {`${title ? `${kind}, ` : ''}${formatDateTimeMedium(new Date(item.watchedAt))}`}
                    </Text>
                  </View>
                </View>
              );
            })}
          </View>
        ))}
        {history.data ? (
          <Pagination
            page={page}
            pageSize={history.data.pageSize}
            totalCount={history.data.totalCount}
            onChange={onPageChange}
            isFetching={history.isFetching}
            label="atividade recente"
          />
        ) : null}
      </SectionState>
    </View>
  );
}

const styles = StyleSheet.create({
  group: { gap: spacing.small },
  month: { textTransform: 'capitalize' },
  row: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: spacing.medium,
    paddingVertical: spacing.small,
    borderBottomWidth: borderWidths.thin,
    borderBottomColor: colors.border,
  },
  copy: { flex: 1, gap: spacing.extraSmall },
});
