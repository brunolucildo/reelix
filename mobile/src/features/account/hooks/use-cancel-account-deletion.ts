import { useMutation, useQueryClient } from '@tanstack/react-query';

import { cancelAccountDeletion } from '@/features/account/api/account-api';
import { accountQueryKeys } from '@/features/account/query-keys';
import type { AuthenticatedAccount } from '@/features/account/api/account-api';
import { useToast } from '@/providers/toast-provider';

/** Reactivates the account inside the grace period and reloads everything the lock had blocked. */
export function useCancelAccountDeletion() {
  const queryClient = useQueryClient();
  const { showError, showToast } = useToast();

  return useMutation({
    mutationFn: cancelAccountDeletion,
    onSuccess: () => {
      queryClient.setQueryData<AuthenticatedAccount | undefined>(accountQueryKeys.me, (current) =>
        current ? { ...current, deletionScheduledFor: null } : current,
      );
      void queryClient.invalidateQueries();
      showToast('Exclusão cancelada. Sua conta voltou ao normal.', 'success');
    },
    onError: () => showError('Não foi possível cancelar a exclusão. Tente novamente.'),
  });
}
