import { useMutation, useQueryClient } from '@tanstack/react-query';

import { blockPerson } from '@/features/moderation/api/moderation-api';
import { useToast } from '@/providers/toast-provider';

type Variables = { accountId: string; displayName: string };

/**
 * Blocks a person. Everything already on screen is reloaded: comments, profiles, friends and activity
 * of the blocked person disappear without leaving the screen (spec 0030, R17).
 */
export function useBlockPerson() {
  const queryClient = useQueryClient();
  const { showError, showToast } = useToast();

  return useMutation({
    mutationFn: ({ accountId }: Variables) => blockPerson(accountId),
    onSuccess: (_, { displayName }) => {
      void queryClient.invalidateQueries();
      showToast(`Você bloqueou ${displayName}. Dá para desbloquear em Configurações.`, 'success');
    },
    onError: () => showError('Não foi possível bloquear esta pessoa. Tente de novo.'),
  });
}
