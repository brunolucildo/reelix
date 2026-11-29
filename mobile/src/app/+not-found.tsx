import { useRouter } from 'expo-router';

import { ScreenHeader } from '@/components/navigation/screen-header';
import { EmptyState, Screen } from '@/components/ui';
import { useAuthSession } from '@/providers/auth-provider';

/**
 * Any address without a route (spec 0025): an explanation in pt-BR and one way back, to the Home
 * with a session or to the sign-in without one. It reads nothing from the account.
 */
export default function NotFoundScreen() {
  const router = useRouter();
  const { session } = useAuthSession();
  const signedIn = session !== null;

  return (
    <Screen gap="large">
      <ScreenHeader title="Página não encontrada" />
      <EmptyState
        illustration
        title="Este endereço não existe no Reelix."
        description="O link pode estar incompleto ou ter mudado."
        action={{
          label: signedIn ? 'Ir para o Início' : 'Ir para a entrada',
          onPress: () => router.replace(signedIn ? '/home' : '/'),
        }}
      />
    </Screen>
  );
}
