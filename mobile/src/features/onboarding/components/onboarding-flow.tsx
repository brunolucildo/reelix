import { useRouter } from 'expo-router';
import { useState } from 'react';
import { StyleSheet, View } from 'react-native';

import { BackButton } from '@/components/navigation/back-button';
import { Button, ConfirmDialog, ProgressBar, Screen, Text } from '@/components/ui';
import type { OnboardingPreferences } from '@/features/onboarding/api/onboarding-api';
import { FavoritesStep } from '@/features/onboarding/components/favorites-step';
import { GenresStep } from '@/features/onboarding/components/genres-step';
import { onboardingSteps, useOnboardingFlow } from '@/features/onboarding/hooks/use-onboarding-flow';
import { borderWidths, colors, dimensions, spacing } from '@/theme/tokens';

type Props = {
  preferences: OnboardingPreferences;
  isEditing: boolean;
};

const selectionKeys = ['movieGenreIds', 'seriesGenreIds', 'favoriteMovieIds', 'favoriteSeriesIds'] as const;

/** The onboarding wizard: numbered step and progress, the current step and its actions. */
export function OnboardingFlow({ preferences, isEditing }: Props) {
  const router = useRouter();
  const flow = useOnboardingFlow(preferences, isEditing);
  const { step, safeIndex, nextStep, isBusy, isSaving, selection } = flow;
  const total = onboardingSteps.length;
  const [confirmLeave, setConfirmLeave] = useState(false);
  const hasUnsavedChanges = selectionKeys.some(
    (key) => [...selection[key]].sort().join() !== [...preferences[key]].sort().join(),
  );
  const leave = () => {
    if (isEditing) router.back();
    else router.replace('/home');
  };
  const askToLeave = () => (hasUnsavedChanges ? setConfirmLeave(true) : leave());

  return (
    <Screen gap="large">
      <View style={styles.topBar}>
        <BackButton onPress={step === 'welcome' && !isEditing ? undefined : safeIndex === 0 ? askToLeave : flow.goBack} />
        <View style={styles.progress}>
          <Text variant="caption" weight="semiBold" tone="secondary" numeric>
            {`Etapa ${safeIndex + 1} de ${total}`}
          </Text>
          <ProgressBar value={(safeIndex + 1) / total} label={`Etapa ${safeIndex + 1} de ${total}`} />
        </View>
      </View>

      {step === 'welcome' ? (
        <View style={styles.block}>
          <Text header variant="title" weight="extraBold">Vamos encontrar seu próximo favorito</Text>
          <Text variant="body" tone="secondary">
            Escolha alguns gêneros e títulos para a Home sugerir o que combina com você.
          </Text>
        </View>
      ) : null}

      {step === 'genres' ? <GenresStep flow={flow} /> : null}
      {flow.isFavoriteStep ? <FavoritesStep flow={flow} /> : null}

      {step === 'review' ? (
        <View style={styles.block}>
          <Text header variant="title" weight="extraBold">Confira suas escolhas</Text>
          <View>
            <SummaryRow label="Gêneros" value={selection.movieGenreIds.length + selection.seriesGenreIds.length} />
            <SummaryRow label="Filmes favoritos" value={selection.favoriteMovieIds.length} />
            <SummaryRow label="Séries favoritas" value={selection.favoriteSeriesIds.length} />
          </View>
          <Text variant="bodySmall" tone="secondary">Você pode mudar tudo isso depois, em Configurações.</Text>
        </View>
      ) : null}

      {flow.selectionNotice ? (
        <Text accessibilityLiveRegion="polite" variant="bodySmall" weight="medium" tone="warning">{flow.selectionNotice}</Text>
      ) : null}

      <View style={styles.actions}>
        {step === 'review' ? (
          <Button
            label={isEditing ? 'Salvar preferências' : 'Concluir'}
            loading={isBusy}
            onPress={() => void flow.finish()}
          />
        ) : nextStep ? (
          <Button
            label={step === 'welcome' ? 'Começar' : 'Continuar'}
            loading={isSaving}
            onPress={() => void flow.continueTo(nextStep)}
          />
        ) : null}
        {step !== 'welcome' && step !== 'review' ? (
          <Button
            label="Pular esta etapa"
            variant="quiet"
            disabled={isBusy}
            onPress={() => { if (nextStep) void flow.continueTo(nextStep); }}
          />
        ) : null}
        {isEditing ? <Button label="Cancelar edição" variant="quiet" onPress={askToLeave} /> : null}
      </View>

      <ConfirmDialog
        visible={confirmLeave}
        title="Sair sem salvar?"
        description="As escolhas desta etapa ainda não foram salvas e serão perdidas."
        confirmLabel="Sair sem salvar"
        cancelLabel="Continuar escolhendo"
        destructive
        onConfirm={() => {
          setConfirmLeave(false);
          leave();
        }}
        onCancel={() => setConfirmLeave(false)}
      />
    </Screen>
  );
}

function SummaryRow({ label, value }: { label: string; value: number }) {
  return (
    <View accessible accessibilityLabel={`${label}: ${value}`} style={styles.summaryRow}>
      <Text variant="bodySmall" tone="secondary">{label}</Text>
      <Text variant="body" weight="bold" numeric>{String(value)}</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  topBar: { flexDirection: 'row', alignItems: 'center', gap: spacing.medium },
  progress: { flex: 1, gap: spacing.extraSmall },
  block: { gap: spacing.medium },
  summaryRow: {
    minHeight: dimensions.controlHeight,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    borderBottomWidth: borderWidths.thin,
    borderBottomColor: colors.border,
  },
  actions: { gap: spacing.small },
});
