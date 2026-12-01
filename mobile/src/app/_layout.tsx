import { QueryClientProvider } from '@tanstack/react-query';
import {
  PlusJakartaSans_400Regular,
  PlusJakartaSans_500Medium,
  PlusJakartaSans_600SemiBold,
  PlusJakartaSans_700Bold,
  PlusJakartaSans_800ExtraBold,
} from '@expo-google-fonts/plus-jakarta-sans';
import { useFonts } from 'expo-font';
import { Stack } from 'expo-router';
import * as SplashScreen from 'expo-splash-screen';
import { useEffect } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import * as Notifications from 'expo-notifications';

import { BrandMark } from '@/components/ui/brand-mark';
import { LoadingState } from '@/components/ui/loading-state';
import { createQueryClient } from '@/lib/query/create-query-client';
import { notifyUnauthorized } from '@/lib/query/unauthorized-listener';
import { AuthProvider, useAuthSession } from '@/providers/auth-provider';
import { SessionExpiryListener } from '@/providers/session-expiry-listener';
import { ToastProvider } from '@/providers/toast-provider';
import { colors, dimensions, fontFamily, motion, spacing, typography } from '@/theme/tokens';
import { PendingDeletionScreen } from '@/features/account/components/pending-deletion-screen';
import { useAccountGate } from '@/features/account/hooks/use-account-gate';
import { useHomeAfterSignIn } from '@/features/auth/hooks/use-home-after-sign-in';
import { usePendingDestination } from '@/features/links/hooks/use-pending-destination';
import { useOpenNotification } from '@/features/notifications/hooks/use-open-notification';

const queryClient = createQueryClient(notifyUnauthorized);

// Keep the native splash until the typeface resolves, then hand over to the full-screen loading,
// which draws the same logo at the same size (spec 0033). Expo Router would hide it on the first
// frame otherwise, showing a bare wait. `fade` only applies on iOS; Android fades by default.
void SplashScreen.preventAutoHideAsync();
SplashScreen.setOptions({ duration: motion.duration.entrance, fade: true });

Notifications.setNotificationHandler({
  handleNotification: async () => ({
    shouldShowBanner: true,
    shouldShowList: true,
    shouldPlaySound: true,
    shouldSetBadge: false,
  }),
});

function RootNavigator() {
  const { session, isLoading, initializationError, retryInitialization } = useAuthSession();
  useOpenNotification(session !== null);
  useHomeAfterSignIn(session !== null);
  const { account, waiting: waitingForAccount } = useAccountGate(session !== null);
  usePendingDestination({
    signedIn: session !== null,
    loading: isLoading,
    blocked: Boolean(account.data?.deletionScheduledFor),
  });

  if (isLoading) {
    return (
      <LoadingState variant="fullscreen" label="Carregando sua sessão" />
    );
  }

  if (initializationError) {
    return (
      <View style={styles.centered}>
        <BrandMark variant="symbol" testID="root-error-brand" />
        <Text accessibilityRole="header" style={styles.errorTitle}>
          Não foi possível iniciar o Reelix
        </Text>
        <Text style={styles.errorText}>{initializationError}</Text>
        <Pressable
          accessibilityRole="button"
          accessibilityLabel="Tentar novamente"
          onPress={retryInitialization}
          style={styles.retry}
        >
          <Text style={styles.retryText}>Tentar novamente</Text>
        </Pressable>
      </View>
    );
  }

  const isAuthenticated = session !== null;

  // A deactivated account (spec 0027) sees only the pending deletion screen; the account is read
  // before the app so no screen starts requests that would all answer 403.
  if (waitingForAccount) {
    return <LoadingState variant="fullscreen" label="Carregando sua conta" />;
  }
  if (isAuthenticated && account.data?.deletionScheduledFor) {
    return <PendingDeletionScreen scheduledFor={account.data.deletionScheduledFor} />;
  }

  return (
    <Stack screenOptions={{ headerShown: false, contentStyle: styles.screen }}>
      <Stack.Protected guard={!isAuthenticated}>
        <Stack.Screen name="index" />
        <Stack.Screen name="sign-up" />
        <Stack.Screen name="forgot-password" />
      </Stack.Protected>
      <Stack.Protected guard={isAuthenticated}>
        <Stack.Screen name="(tabs)" />
        <Stack.Screen name="onboarding" />
        <Stack.Screen name="edit-profile" />
        <Stack.Screen name="tracking" />
        <Stack.Screen name="notifications" />
        <Stack.Screen name="gamification" />
        <Stack.Screen name="settings" />
        <Stack.Screen name="account" />
        <Stack.Screen name="blocked-people" />
        <Stack.Screen name="my-ratings" />
        <Stack.Screen name="social-profile/[accountId]" />
        <Stack.Screen name="title/[provider]/[contentType]/[externalId]" />
        <Stack.Screen name="episode/[provider]/[externalSeriesId]/[seasonNumber]/[episodeId]" />
        <Stack.Screen name="auth/reset-password" />
      </Stack.Protected>
      <Stack.Screen name="auth/callback" />
    </Stack>
  );
}

export default function RootLayout() {
  const [fontsLoaded, fontError] = useFonts({
    [fontFamily.regular]: PlusJakartaSans_400Regular,
    [fontFamily.medium]: PlusJakartaSans_500Medium,
    [fontFamily.semiBold]: PlusJakartaSans_600SemiBold,
    [fontFamily.bold]: PlusJakartaSans_700Bold,
    [fontFamily.extraBold]: PlusJakartaSans_800ExtraBold,
  });
  const fontsSettled = fontsLoaded || Boolean(fontError);

  // Both outcomes hide the splash: with an error the app shows its error screen, never a stuck splash.
  useEffect(() => {
    if (fontsSettled) SplashScreen.hide();
  }, [fontsSettled]);

  if (!fontsSettled) {
    return (
      <LoadingState variant="fullscreen" label="Carregando" hideLabel />
    );
  }

  if (fontError) {
    return (
      <View style={styles.centered}>
        <BrandMark variant="symbol" testID="root-error-brand" />
        <Text accessibilityRole="alert" style={styles.errorTitle}>
          Não foi possível carregar a tipografia do Reelix.
        </Text>
      </View>
    );
  }

  return (
    <QueryClientProvider client={queryClient}>
      <ToastProvider>
        <AuthProvider>
          <SessionExpiryListener />
          <RootNavigator />
        </AuthProvider>
      </ToastProvider>
    </QueryClientProvider>
  );
}

const styles = StyleSheet.create({
  screen: {
    backgroundColor: colors.background,
  },
  centered: {
    flex: 1,
    alignItems: 'center',
    justifyContent: 'center',
    gap: spacing.small,
    padding: spacing.large,
    backgroundColor: colors.background,
  },
  errorTitle: {
    color: colors.textPrimary,
    fontSize: typography.section,
    fontFamily: fontFamily.bold,
    textAlign: 'center',
  },
  errorText: {
    color: colors.textSecondary,
    fontSize: typography.body,
    fontFamily: fontFamily.regular,
    textAlign: 'center',
  },
  retry: {
    minHeight: dimensions.minimumTouchTarget,
    justifyContent: 'center',
    paddingHorizontal: spacing.medium,
  },
  retryText: {
    color: colors.brand,
    fontSize: typography.body,
    fontFamily: fontFamily.bold,
  },
});
