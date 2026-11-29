import { StyleSheet, View } from 'react-native';

import { Text } from '@/components/ui';
import type { GamificationStatistics } from '@/features/gamification/api/gamification-api';
import { formatNumber } from '@/lib/format';
import { spacing } from '@/theme/tokens';

/** Counters and estimated watch time of a statistics period, as numbers over their labels. */
export function StatisticsSummary({ statistics }: { statistics: GamificationStatistics }) {
  const known = statistics.itemsWithRuntime;
  const total = statistics.itemsWithRuntime + statistics.itemsWithoutRuntime;
  return (
    <View style={styles.statistics}>
      <View style={styles.grid}>
        <Stat label="Filmes" value={statistics.moviesWatched} />
        <Stat label="Episódios" value={statistics.episodesWatched} />
        <Stat label="Séries" value={statistics.seriesExplored} />
        <Stat label="Gêneros de filmes" value={statistics.genresExplored} />
      </View>
      <Text variant="bodySmall" tone="secondary">
        {statistics.estimatedWatchHours === null
          ? 'Ainda não dá para estimar o tempo: nenhum título registrado tem duração conhecida.'
          : `Cerca de ${formatNumber(statistics.estimatedWatchHours, { maximumFractionDigits: 1 })} h assistidas, estimadas pela duração de ${known} de ${total} registros.`}
      </Text>
      {statistics.moviesMissingGenreMetadata > 0 ? (
        <Text variant="caption" tone="secondary">
          Alguns filmes ainda não têm gêneros conhecidos e não contam como gênero explorado.
        </Text>
      ) : null}
    </View>
  );
}

function Stat({ label, value }: { label: string; value: number }) {
  return (
    <View accessible accessibilityLabel={`${label}: ${value}`} style={styles.stat}>
      <Text variant="title" weight="bold" numeric>{formatNumber(value)}</Text>
      <Text variant="caption" tone="secondary">{label}</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  statistics: { gap: spacing.medium },
  grid: { flexDirection: 'row', flexWrap: 'wrap', rowGap: spacing.medium },
  stat: { flexBasis: '50%', gap: spacing.extraSmall },
});
