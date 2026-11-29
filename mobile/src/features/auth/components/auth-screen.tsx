import type { PropsWithChildren } from 'react';
import { usePathname } from 'expo-router';
import { StyleSheet, View } from 'react-native';

import ReelixLogo from '@/assets/brand/logos/logo-horizontal.svg';
import { BackButton } from '@/components/navigation/back-button';
import { Card } from '@/components/ui/card';
import { Screen } from '@/components/ui/screen';
import { Text } from '@/components/ui/text';
import { colors, dimensions, lineHeights, radii, spacing } from '@/theme/tokens';

type AuthScreenProps = PropsWithChildren<{
  title: string;
  subtitle: string;
}>;

export function AuthScreen({ title, subtitle, children }: AuthScreenProps) {
  const pathname = usePathname();
  return (
    <Screen centered contentMaxWidth={dimensions.formMaxWidth} contentStyle={styles.container}>
      {pathname !== '/' ? <BackButton /> : null}
      <View style={styles.brandBlock}>
        <ReelixLogo
          accessibilityLabel="Reelix — filmes e séries"
          style={styles.logo}
          width="100%"
          height={dimensions.heroLogoHeight}
        />
        <View style={styles.brandRule} />
      </View>
      <View style={styles.heading}>
        <Text header variant="display">
          {title}
        </Text>
        <Text tone="secondary" style={styles.subtitle}>
          {subtitle}
        </Text>
      </View>
      <Card variant="form">
        <View style={styles.form}>{children}</View>
      </Card>
    </Screen>
  );
}

const styles = StyleSheet.create({
  container: {
    paddingVertical: spacing.medium,
  },
  brandBlock: {
    alignItems: 'center',
    gap: spacing.medium,
  },
  logo: {
    width: '100%',
    maxWidth: dimensions.heroLogoMaxWidth,
    height: dimensions.heroLogoHeight,
    alignSelf: 'center',
  },
  brandRule: {
    width: dimensions.accentBarWidth,
    height: dimensions.accentBarHeight,
    borderRadius: radii.pill,
    backgroundColor: colors.brand,
  },
  heading: {
    gap: spacing.small,
  },
  subtitle: {
    lineHeight: lineHeights.section,
  },
  form: {
    gap: spacing.medium,
  },
});
