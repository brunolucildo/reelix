import type { PropsWithChildren } from 'react';
import { usePathname } from 'expo-router';
import { StyleSheet, View } from 'react-native';

import ReelixLogo from '@/assets/brand/logos/logo-white.svg';
import { BackButton } from '@/components/navigation/back-button';
import { Screen, Text } from '@/components/ui';
import { dimensions, spacing } from '@/theme/tokens';

type AuthScreenProps = PropsWithChildren<{
  title: string;
  subtitle: string;
}>;

/**
 * Frame of the sign-in, sign-up and password screens: the logo is the hero, then one title and
 * the form, all left-aligned on the dark background (no card around the form).
 */
export function AuthScreen({ title, subtitle, children }: AuthScreenProps) {
  const pathname = usePathname();
  return (
    <Screen contentMaxWidth={dimensions.formMaxWidth} gap="large" contentStyle={styles.container}>
      {pathname !== '/' ? <BackButton /> : null}
      <ReelixLogo
        accessibilityLabel="Reelix"
        width={dimensions.logoWidth * 1.5}
        height={dimensions.logoHeight * 1.5}
        style={styles.logo}
      />
      <View style={styles.heading}>
        <Text header variant="display">
          {title}
        </Text>
        <Text tone="secondary">{subtitle}</Text>
      </View>
      <View style={styles.form}>{children}</View>
    </Screen>
  );
}

const styles = StyleSheet.create({
  container: { paddingTop: spacing.large },
  logo: { alignSelf: 'flex-start' },
  heading: { gap: spacing.small },
  form: { gap: spacing.medium },
});
