import { useRouter } from 'expo-router';
import { StyleSheet, View } from 'react-native';

import { Icon } from '@/components/ui/icon';
import { IconAction } from '@/components/ui/icon-action';
import { useAuthSession } from '@/providers/auth-provider';
import { spacing, zIndices } from '@/theme/tokens';

type Props = {
  onPress?: () => void;
};

export function BackButton({ onPress }: Props) {
  const router = useRouter();
  const { session } = useAuthSession();

  const goBack = () => {
    if (onPress) {
      onPress();
    } else if (router.canGoBack()) {
      router.back();
    } else {
      router.replace(session ? '/home' : '/');
    }
  };

  return (
    <View style={styles.navigation}>
      <IconAction label="Voltar" onPress={goBack}>
        <Icon name="arrow-down" rotate={90} />
      </IconAction>
      <IconAction
        label="Ir para Home"
        onPress={() => {
          if (session) router.dismissTo('/home');
          else router.replace('/');
        }}
      >
        <Icon name="home" />
      </IconAction>
    </View>
  );
}

const styles = StyleSheet.create({
  navigation: { flexDirection: 'row', alignItems: 'center', gap: spacing.small, alignSelf: 'flex-start', zIndex: zIndices.raised },
});
