import { useRouter } from 'expo-router';
import { View } from 'react-native';

import { ScreenHeader } from '@/components/navigation/screen-header';
import { ListRow, Screen } from '@/components/ui';

export default function SettingsScreen() {
  const router = useRouter();
  return (
    <Screen gap="large">
      <ScreenHeader title="Configurações" back />
      <View>
        <ListRow label="Perfil e privacidade" onPress={() => router.push('/edit-profile')} />
        <ListRow
          label="Gêneros e títulos favoritos"
          onPress={() => router.push({ pathname: '/onboarding', params: { edit: '1' } })}
        />
        <ListRow label="Notificações" onPress={() => router.push('/notifications')} />
        <ListRow label="Pessoas bloqueadas" onPress={() => router.push('/blocked-people')} />
        <ListRow label="Conta e dados" onPress={() => router.push('/account')} />
      </View>
    </Screen>
  );
}
