import { useRouter } from 'expo-router';
import { useState } from 'react';

import { Button } from '@/components/ui/button';
import { ConfirmDialog } from '@/components/ui/confirm-dialog';
import { useAccount } from '@/features/account/hooks/use-account';
import { useProfile } from '@/features/profile/hooks/use-profile';
import { createInviteMessage } from '@/features/social/invite';
import { useToast } from '@/providers/toast-provider';
import { shareInvite } from '@/services/share-invite';

/**
 * "Convidar amigos": shares a link to the own profile (spec 0029, R6). A profile that is private and
 * not discoverable is not visible to the person who opens the link, so the person is told first.
 */
export function InviteFriends() {
  const router = useRouter();
  const { showError, showToast } = useToast();
  const account = useAccount(true);
  const profile = useProfile('Não foi possível carregar o seu perfil.');
  const [warning, setWarning] = useState(false);
  const [sharing, setSharing] = useState(false);
  const ready = Boolean(account.data && profile.data);

  const share = async () => {
    if (!account.data) {
      return;
    }
    setSharing(true);
    try {
      const result = await shareInvite(createInviteMessage(account.data.id));
      if (result === 'copied') {
        showToast('Convite copiado. Cole em uma conversa.', 'success');
      }
    } catch {
      showError('Não foi possível compartilhar o convite.');
    } finally {
      setSharing(false);
    }
  };

  const onPress = () => {
    if (!profile.data) {
      return;
    }
    if (!profile.data.profileIsPublic && !profile.data.isDiscoverable) {
      setWarning(true);
      return;
    }
    void share();
  };

  return (
    <>
      <Button
        label="Convidar amigos"
        variant="secondary"
        disabled={!ready}
        loading={sharing}
        onPress={onPress}
      />
      <ConfirmDialog
        visible={warning}
        title="Seu perfil está privado"
        description="Seu perfil está privado e não aparece nas buscas, então quem abrir o convite não vai conseguir vê-lo. Torne o perfil público ou descobrível para convidar amigos."
        confirmLabel="Editar perfil"
        onConfirm={() => {
          setWarning(false);
          router.push('/edit-profile');
        }}
        onCancel={() => setWarning(false)}
      />
    </>
  );
}
