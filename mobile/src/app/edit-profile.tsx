import { SectionState } from '@/components/feedback/section-state';
import { ScreenHeader } from '@/components/navigation/screen-header';
import { Screen } from '@/components/ui';
import { ProfileEditor } from '@/features/profile/components/profile-editor';
import { useProfile } from '@/features/profile/hooks/use-profile';

export default function EditProfileScreen() {
  const profile = useProfile('Não foi possível carregar o perfil. Verifique sua conexão e tente novamente.');

  if (profile.data) return <ProfileEditor initialProfile={profile.data} />;

  return (
    <Screen gap="large">
      <ScreenHeader title="Editar perfil" back />
      <SectionState
        loading={profile.isPending}
        loadingLabel="Carregando perfil"
        skeleton="block"
        error={{ message: 'Não foi possível carregar o perfil.', onRetry: () => void profile.refetch(), retrying: profile.isFetching }}
      />
    </Screen>
  );
}
