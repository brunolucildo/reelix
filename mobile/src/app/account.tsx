import { useState } from 'react';
import { StyleSheet, View } from 'react-native';

import { ScreenHeader } from '@/components/navigation/screen-header';
import { Button, Screen, SectionHeader, Text } from '@/components/ui';
import { DeleteAccountDialog } from '@/features/account/components/delete-account-dialog';
import { useExportAccountData } from '@/features/account/hooks/use-export-account-data';
import { spacing } from '@/theme/tokens';

/** Conta e dados: levar os dados embora e excluir a conta (spec 0027). */
export default function AccountScreen() {
  const exportData = useExportAccountData();
  const [deleting, setDeleting] = useState(false);

  return (
    <Screen gap="large">
      <ScreenHeader title="Conta e dados" back />
      <View style={styles.section}>
        <SectionHeader title="Exportar meus dados" />
        <Text variant="body" tone="secondary">
          Um arquivo com tudo o que o Reelix guarda sobre você: perfil, histórico, listas, avaliações e amizades. Você pode exportar até 3 vezes por hora.
        </Text>
        <Button label="Exportar meus dados" variant="secondary" loading={exportData.isPending} onPress={() => exportData.mutate()} />
      </View>
      <View style={styles.section}>
        <SectionHeader title="Excluir minha conta" />
        <Text variant="body" tone="secondary">
          A conta fica desativada por 14 dias e depois é apagada de vez. Dentro do prazo, é possível desistir.
        </Text>
        <Button label="Excluir minha conta" variant="destructive" onPress={() => setDeleting(true)} />
      </View>
      <DeleteAccountDialog visible={deleting} onClose={() => setDeleting(false)} />
    </Screen>
  );
}

const styles = StyleSheet.create({
  section: { gap: spacing.medium },
});
