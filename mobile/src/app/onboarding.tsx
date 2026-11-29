import { Redirect, useLocalSearchParams } from 'expo-router';

import { SectionState } from '@/components/feedback/section-state';
import { ScreenHeader } from '@/components/navigation/screen-header';
import { Screen } from '@/components/ui';
import { OnboardingFlow } from '@/features/onboarding/components/onboarding-flow';
import { useOnboardingPreferences } from '@/features/onboarding/hooks/use-onboarding-preferences';

export default function OnboardingScreen() {
  const params = useLocalSearchParams<{ edit?: string }>();
  const isEditing = params.edit === '1';
  const preferences = useOnboardingPreferences(
    'Não foi possível carregar suas preferências. Verifique sua conexão e tente novamente.',
  );

  if (!preferences.data) {
    return (
      <Screen gap="large">
        <ScreenHeader title="Suas preferências" />
        <SectionState
          loading={preferences.isPending}
          loadingLabel="Preparando suas preferências"
          skeleton="block"
          error={{ message: 'Não foi possível carregar suas preferências.', onRetry: () => void preferences.refetch(), retrying: preferences.isFetching }}
        />
      </Screen>
    );
  }

  if (preferences.data.isComplete && !isEditing) {
    return <Redirect href="/home" />;
  }

  return <OnboardingFlow preferences={preferences.data} isEditing={isEditing} />;
}
