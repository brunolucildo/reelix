import { Link, useRouter } from 'expo-router';
import { useState } from 'react';
import { Pressable, StyleSheet, View } from 'react-native';

import TmdbLogo from '@/assets/brand/logos/tmdb-logo-blue.svg';
import { HeaderActions, ScreenHeader } from '@/components/navigation/screen-header';
import { Button, ConfirmDialog, ErrorState, ListRow, Screen, Skeleton, Text, UserAvatar } from '@/components/ui';
import { useGamificationDashboard } from '@/features/gamification/hooks/use-gamification-dashboard';
import { useProfile } from '@/features/profile/hooks/use-profile';
import { useAuthSession } from '@/providers/auth-provider';
import { useToast } from '@/providers/toast-provider';
import { dimensions, spacing } from '@/theme/tokens';

/**
 * The Perfil tab: who the caller is, the destinations that used to live in the side menu
 * (achievements, own ratings, settings) and signing out, which always asks first.
 */
export function ProfileHub() {
  const router = useRouter();
  const { signOut } = useAuthSession();
  const { showError } = useToast();
  const profile = useProfile('Não foi possível carregar seu perfil. Verifique a conexão e tente de novo.');
  const dashboard = useGamificationDashboard();
  const [confirming, setConfirming] = useState(false);
  const [signingOut, setSigningOut] = useState(false);
  const achievements = dashboard.data?.achievements;
  const earned = achievements?.filter((item) => item.isEarned).length ?? 0;

  const leave = async () => {
    setSigningOut(true);
    try {
      await signOut();
    } catch (error) {
      showError(error instanceof Error ? error.message : 'Não foi possível sair da conta. Tente de novo.');
    } finally {
      setSigningOut(false);
      setConfirming(false);
    }
  };

  return (
    <Screen gap="large">
      <ScreenHeader title="Perfil" actions={<HeaderActions />} />
      {profile.isPending ? (
        <View accessible accessibilityRole="progressbar" accessibilityLabel="Carregando seu perfil" style={styles.identity}>
          <Skeleton width={dimensions.avatarSize} height={dimensions.avatarSize} radius="pill" />
          <View style={styles.identityText}>
            <Skeleton width="60%" height={spacing.large} />
            <Skeleton width="40%" height={spacing.medium} />
          </View>
        </View>
      ) : profile.isError ? (
        <ErrorState
          message="Não foi possível carregar seu perfil. Verifique a conexão e tente de novo."
          onRetry={() => void profile.refetch()}
          retrying={profile.isRefetching}
        />
      ) : (
        <View style={styles.identityBlock}>
          <View style={styles.identity}>
            <UserAvatar
              name={profile.data.displayName ?? 'Você'}
              avatarKey={profile.data.avatarKey}
              uri={profile.data.avatarUrl}
              size={dimensions.avatarSize}
            />
            <View style={styles.identityText}>
              <Text variant="section">{profile.data.displayName ?? 'Sem nome de exibição'}</Text>
              <Text variant="bodySmall" tone="secondary">
                {profile.data.profileIsPublic ? 'Perfil público' : 'Perfil privado'}
              </Text>
            </View>
          </View>
          {profile.data.biography ? <Text variant="body">{profile.data.biography}</Text> : null}
          <Button label="Editar perfil" variant="secondary" onPress={() => router.push('/edit-profile')} />
        </View>
      )}

      <View>
        <ListRow
          label="Conquistas"
          detail={achievements ? `${earned} de ${achievements.length}` : undefined}
          onPress={() => router.push('/gamification')}
        />
        <ListRow label="Minhas avaliações" onPress={() => router.push('/my-ratings')} />
        <ListRow label="Configurações" onPress={() => router.push('/settings')} />
      </View>

      <View style={styles.credits}>
        <Link href="https://www.themoviedb.org" asChild>
          <Pressable accessibilityRole="link" accessibilityLabel="Dados de catálogo do The Movie Database (TMDB)" style={styles.tmdb}>
            <TmdbLogo width={dimensions.attributionLogoWidth} height={dimensions.attributionLogoHeight} />
          </Pressable>
        </Link>
        <Text variant="caption" tone="secondary">
          Este app usa a API do TMDB, mas não é endossado nem certificado pelo TMDB.
        </Text>
      </View>

      <Button label="Sair da conta" variant="quiet" onPress={() => setConfirming(true)} />
      <ConfirmDialog
        visible={confirming}
        title="Sair da conta?"
        description="Você vai precisar entrar de novo com e-mail e senha neste aparelho."
        confirmLabel="Sair da conta"
        cancelLabel="Continuar conectado"
        destructive
        busy={signingOut}
        onConfirm={() => void leave()}
        onCancel={() => setConfirming(false)}
      />
    </Screen>
  );
}

const styles = StyleSheet.create({
  identityBlock: { gap: spacing.medium },
  identity: { flexDirection: 'row', alignItems: 'center', gap: spacing.medium },
  identityText: { flex: 1, gap: spacing.extraSmall },
  credits: { gap: spacing.small, alignItems: 'flex-start' },
  tmdb: { minHeight: dimensions.minimumTouchTarget, justifyContent: 'center' },
});
