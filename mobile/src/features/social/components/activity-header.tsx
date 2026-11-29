import { Text, View } from 'react-native';

import FriendsIcon from '@/assets/brand/navigation-icons/friends.svg';
import { Button } from '@/components/ui/button';
import { SegmentedControl } from '@/components/ui/segmented-control';
import { socialStyles as styles } from '@/features/social/components/social-styles';
import type { ActivityFilter } from '@/features/social/hooks/use-social-screen';
import { dimensions } from '@/theme/tokens';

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
      <Text style={styles.sectionTitle}>{tab === 'feed' ? 'Na sua rede' : 'Histórico de atividades'}</Text>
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
      {visibleCount === 0 && isEmptyState ? <View style={styles.emptyState}>
        <FriendsIcon width={dimensions.avatarSize} height={dimensions.avatarSize} />
        <Text style={styles.sectionTitle}>{loadedCount ? 'Nenhuma atividade deste tipo' : 'Sua próxima descoberta vem de uma amizade'}</Text>
        <Text style={styles.secondaryText}>{loadedCount ? 'Não há atividades deste tipo entre as carregadas.' : 'As atividades que seus amigos compartilharem com você aparecerão aqui.'}</Text>
        {!loadedCount ? <Button label="Encontrar pessoas" onPress={onFindPeople} /> : null}
      </View> : null}
    </View>
  );
}
