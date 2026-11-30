import { StyleSheet, View } from 'react-native';

import { Button, Screen, Text } from '@/components/ui';
import { DocumentTitle } from '@/components/navigation/document-title';
import { useCancelAccountDeletion } from '@/features/account/hooks/use-cancel-account-deletion';
import { useExportAccountData } from '@/features/account/hooks/use-export-account-data';
import { formatDateLong } from '@/lib/format';
import { useAuthSession } from '@/providers/auth-provider';
import { useToast } from '@/providers/toast-provider';
import { spacing } from '@/theme/tokens';

type Props = {
  /** When the account will be deleted for good (ISO date). */
  scheduledFor: string;
};

/**
 * What a deactivated account sees instead of the app (spec 0027, R7): the date, a way back and the
 * export. Nothing else works until the deletion is cancelled, so there is no navigation here.
 */
export function PendingDeletionScreen({ scheduledFor }: Props) {
  const cancel = useCancelAccountDeletion();
  const exportData = useExportAccountData();
  const { signOut } = useAuthSession();
  const { showError } = useToast();

  return (
    <Screen gap="large" centered>
      <DocumentTitle title="Conta em exclusão" />
      <View style={styles.copy}>
        <Text header variant="display">
          Sua conta será excluída em {formatDateLong(new Date(scheduledFor))}.
        </Text>
        <Text variant="body" tone="secondary">
          Até lá, ela fica desativada: ninguém vê seu perfil e o app não abre. Cancelar a exclusão traz tudo de volta como estava.
        </Text>
      </View>
      <View style={styles.actions}>
        <Button label="Cancelar exclusão" loading={cancel.isPending} onPress={() => cancel.mutate()} />
        <Button label="Exportar meus dados" variant="secondary" loading={exportData.isPending} onPress={() => exportData.mutate()} />
        <Button
          label="Sair"
          variant="quiet"
          onPress={() => void signOut().catch(() => showError('Não foi possível sair agora. Tente novamente.'))}
        />
      </View>
    </Screen>
  );
}

const styles = StyleSheet.create({
  copy: { gap: spacing.medium },
  actions: { gap: spacing.small },
});
