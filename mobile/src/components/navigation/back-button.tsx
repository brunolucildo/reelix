import { useRouter } from 'expo-router';
import { StyleSheet, View } from 'react-native';

import { Icon } from '@/components/ui/icon';
import { IconAction } from '@/components/ui/icon-action';
import { useAuthSession } from '@/providers/auth-provider';
import { zIndices } from '@/theme/tokens';

type Props = {
  onPress?: () => void;
};

/** "Voltar" of stack screens. Home is always one tap away in the tab bar, so there is no home button. */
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
    </View>
  );
}

const styles = StyleSheet.create({
  navigation: { alignSelf: 'flex-start', zIndex: zIndices.raised },
});
