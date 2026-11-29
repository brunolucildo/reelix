import { useState } from 'react';
import { Text, View } from 'react-native';

import { ScreenHeader } from '@/components/navigation/screen-header';
import { LoadingState, Screen } from '@/components/ui';
import { EpisodeRegistrationSection } from '@/features/tracking/components/episode-registration-section';
import { MovieRegistrationSection } from '@/features/tracking/components/movie-registration-section';
import { TrackedSeriesListSection } from '@/features/tracking/components/tracked-series-list-section';
import { trackingStyles as styles } from '@/features/tracking/components/tracking-styles';
import { WatchHistorySection } from '@/features/tracking/components/watch-history-section';
import { useTrackingActions } from '@/features/tracking/hooks/use-tracking-actions';

export default function TrackingScreen() {
  const actions = useTrackingActions();
  const [historyPage, setHistoryPage] = useState(1);
  const [seriesPage, setSeriesPage] = useState(1);
  const [confirmation, setConfirmation] = useState<string | null>(null);

  const clearConfirmation = () => setConfirmation(null);
  const movieSaved = (message: string) => {
    setConfirmation(message);
    setHistoryPage(1);
  };
  const episodeSaved = (message: string) => {
    movieSaved(message);
    setSeriesPage(1);
  };

  return (
    <Screen gap="large">
      <ScreenHeader title="Registrar e histórico" subtitle="Marque o que você viu e corrija datas do histórico." back />
      <MovieRegistrationSection actions={actions} onStart={clearConfirmation} onSaved={movieSaved} />
      <EpisodeRegistrationSection actions={actions} onStart={clearConfirmation} onSaved={episodeSaved} />
      <View style={styles.section}>
        {confirmation ? (
          <Text accessibilityLiveRegion="polite" style={styles.watchedCount}>{confirmation}</Text>
        ) : null}
        {actions.isSaving ? <LoadingState label="Salvando seu acompanhamento..." /> : null}
      </View>
      <WatchHistorySection
        actions={actions}
        page={historyPage}
        onPageChange={setHistoryPage}
        onStart={clearConfirmation}
        onSaved={setConfirmation}
        onRemoved={(message, isMovie) => {
          setConfirmation(message);
          setHistoryPage(1);
          if (!isMovie) setSeriesPage(1);
        }}
      />
      <TrackedSeriesListSection page={seriesPage} onPageChange={setSeriesPage} />
    </Screen>
  );
}
