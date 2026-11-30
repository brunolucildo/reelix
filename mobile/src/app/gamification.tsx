import { View } from 'react-native';

import { SectionState } from '@/components/feedback/section-state';
import { ScreenHeader } from '@/components/navigation/screen-header';
import { Screen, SectionHeader, Text } from '@/components/ui';
import { AchievementCard } from '@/features/gamification/components/achievement-card';
import { ActivityHistorySection } from '@/features/gamification/components/activity-history-section';
import { gamificationStyles as shared } from '@/features/gamification/components/gamification-styles';
import { PrivacyRankingSection } from '@/features/gamification/components/privacy-ranking-section';
import { StatisticsSummary } from '@/features/gamification/components/statistics-summary';
import { useGamificationScreen } from '@/features/gamification/hooks/use-gamification-screen';

export default function GamificationScreen() {
  const {
    dashboard, monthLabel, periodStatistics, activityHistory, activityPage, setActivityPage,
    activityTitleById, activityGroups, ranking, preferencesMutation,
  } = useGamificationScreen();

  const header = <ScreenHeader title="Conquistas" subtitle="Calculadas a partir do que você registra como assistido." back />;

  if (!dashboard.data) {
    return (
      <Screen gap="large">
        {header}
        <SectionState
          loading={dashboard.isPending}
          loadingLabel="Carregando conquistas"
          skeleton="rows"
          error={{ message: 'Não foi possível carregar suas conquistas.', onRetry: () => void dashboard.refetch(), retrying: dashboard.isFetching }}
        />
      </Screen>
    );
  }

  const achievements = dashboard.data.achievements;
  const earned = achievements.filter((achievement) => achievement.isEarned).length;

  return (
    <Screen gap="large">
      {header}

      <View>
        <Text variant="bodySmall" tone="secondary" numeric>
          {achievements.length === 0
            ? 'Ainda não há conquistas disponíveis.'
            : `${earned} de ${achievements.length} conquistadas`}
        </Text>
        {achievements.map((achievement) => (
          <AchievementCard key={achievement.code} achievement={achievement} />
        ))}
      </View>

      <View style={shared.section}>
        <SectionHeader title={`Este mês, ${monthLabel}`} />
        <SectionState
          loading={periodStatistics.isPending}
          loadingLabel="Carregando estatísticas do mês"
          skeleton="block"
          error={periodStatistics.isError ? { message: 'Não foi possível carregar as estatísticas do mês.', onRetry: () => void periodStatistics.refetch(), retrying: periodStatistics.isFetching } : null}
        >
          {periodStatistics.data ? <StatisticsSummary statistics={periodStatistics.data} /> : null}
        </SectionState>
      </View>

      <View style={shared.section}>
        <SectionHeader title="Desde o começo" />
        <StatisticsSummary statistics={dashboard.data.lifetimeStatistics} />
      </View>

      <ActivityHistorySection
        history={activityHistory}
        groups={activityGroups}
        titleById={activityTitleById}
        page={activityPage}
        onPageChange={setActivityPage}
      />

      <PrivacyRankingSection
        preferences={dashboard.data.preferences}
        mutation={preferencesMutation}
        ranking={ranking}
      />
    </Screen>
  );
}
