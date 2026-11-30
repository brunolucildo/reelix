import { useState } from 'react';
import { StyleSheet, View } from 'react-native';

import { useDeleteAccount, WrongPasswordError } from '@/features/account/hooks/use-delete-account';
import { Button, Input, ModalDialog, Text } from '@/components/ui';
import { isApiError, toUserMessage } from '@/lib/api-error';
import { useToast } from '@/providers/toast-provider';
import { spacing } from '@/theme/tokens';

type Props = {
  visible: boolean;
  onClose: () => void;
};

/**
 * Asks for the password before scheduling the deletion (spec 0027, R4). A wrong password is an
 * inline message; any other failure is a toast. On success the root shows the pending screen.
 */
export function DeleteAccountDialog({ visible, onClose }: Props) {
  const [password, setPassword] = useState('');
  const [error, setError] = useState<string | null>(null);
  const deleteAccount = useDeleteAccount();
  const { showError } = useToast();

  const close = () => {
    setPassword('');
    setError(null);
    onClose();
  };

  const confirm = () => {
    if (!password) {
      setError('Informe sua senha.');
      return;
    }
    setError(null);
    deleteAccount.mutate(password, {
      onSuccess: close,
      onError: (failure) => {
        if (failure instanceof WrongPasswordError) {
          setError(failure.message);
          return;
        }
        // A sign-in that is too old (clock skew) says what to do in the API's own words.
        const message = isApiError(failure) && failure.code === 'recent_login_required'
          ? failure.message
          : toUserMessage(failure, 'Não foi possível agendar a exclusão. Tente novamente.');
        showError(message);
      },
    });
  };

  return (
    <ModalDialog visible={visible} title="Excluir minha conta" onClose={close} busy={deleteAccount.isPending}>
      <View style={styles.body}>
        <Text variant="body">
          Sua conta fica desativada por 14 dias e depois é apagada de vez. Nesse prazo, entrar de novo permite cancelar.
        </Text>
        <Text variant="bodySmall" tone="secondary">
          Perfil, histórico, listas e amizades são apagados. Seus comentários e avaliações públicos ficam sem nome, como “Usuário Reelix”; para
          removê-los, apague-os antes em Minhas avaliações.
        </Text>
        <Input
          label="Sua senha"
          value={password}
          onChangeText={(value) => {
            setPassword(value);
            setError(null);
          }}
          error={error}
          secureTextEntry
          autoComplete="current-password"
          textContentType="password"
          autoCapitalize="none"
          returnKeyType="done"
          onSubmitEditing={confirm}
        />
        <Button label="Excluir minha conta" variant="destructive" loading={deleteAccount.isPending} onPress={confirm} />
        <Button label="Cancelar" variant="quiet" disabled={deleteAccount.isPending} onPress={close} />
      </View>
    </ModalDialog>
  );
}

const styles = StyleSheet.create({
  body: { gap: spacing.medium },
});
