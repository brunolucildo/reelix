import { useRouter } from 'expo-router';
import { StyleSheet, View } from 'react-native';

import { BackButton } from '@/components/navigation/back-button';
import { Button } from '@/components/ui/button';
import { Screen } from '@/components/ui/screen';
import { Text } from '@/components/ui/text';
import { spacing } from '@/theme/tokens';

export default function SettingsScreen() {
  const router = useRouter();
  return (
    <Screen>
      <BackButton />
      <Text header variant="title" weight="bold">
        Configurações
      </Text>
      <View style={styles.section}>
        <Button label="Perfil e privacidade" variant="secondary" onPress={() => router.push('/profile')} />
        <Button
          label="Preferências de catálogo"
          variant="secondary"
          onPress={() => router.push({ pathname: '/onboarding', params: { edit: '1' } })}
        />
      </View>
    </Screen>
  );
}

const styles = StyleSheet.create({
  section: { gap: spacing.medium },
});
