import { View } from 'react-native';

import { SectionHeader } from '@/components/ui/section-header';

import { EmptyState } from '@/components/ui/empty-state';
import { SegmentedControl } from '@/components/ui/segmented-control';
import { socialStyles as styles } from '@/features/social/components/social-styles';
import type { ActivityFilter } from '@/features/social/hooks/use-social-screen';

const filters = [
  { key: 'all', label: 'Todas' },
  { key: 'watched', label: 'Assistidos' },
  { key: 'ratings', label: 'Avaliações' },
] as const;

type Props = {
  tab: 'feed' | 'activities';
  filter: ActivityFilter;
  onFilterChange: (filter: ActivityFilter) => void;
  /** Number of activities loaded, before the filter. */
  loadedCount: number;
  /** Number shown after the filter. */
  visibleCount: number;
  isEmptyState: boolean;
  onFindPeople: () => void;
};

/** Heading, filter chips and empty state above the activity list of the "Feed" and "Atividades" tabs. */
export function ActivityHeader({ tab, filter, onFilterChange, loadedCount, visibleCount, isEmptyState, onFindPeople }: Props) {
  return (
    <View style={styles.heading}>
      <SectionHeader title={tab === 'feed' ? 'Na sua rede' : 'Histórico de atividades'} />
      {tab === 'activities' ? (
        <SegmentedControl
          appearance="underline"
          stretch={false}
          accessibilityLabel="Filtrar atividades"
          options={filters.map(({ key, label }) => ({ value: key, label }))}
          value={filter}
          onChange={onFilterChange}
        />
      ) : null}
      {visibleCount === 0 && isEmptyState ? (
        <EmptyState
          brand
          title={loadedCount ? 'Nenhuma atividade deste tipo' : 'Nada na sua rede ainda'}
          description={loadedCount ? 'Troque o filtro para ver as outras atividades carregadas.' : 'O que seus amigos compartilharem com você aparece aqui.'}
          action={!loadedCount ? { label: 'Buscar pessoas', onPress: onFindPeople } : undefined}
        />
      ) : null}
    </View>
  );
}
