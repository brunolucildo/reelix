import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';

import { fetchBlockedPeople, unblockPerson } from '@/features/moderation/api/moderation-api';
import { moderationQueryKeys } from '@/features/moderation/query-keys';
import { useToast } from '@/providers/toast-provider';

/** The people the caller blocked, newest first. */
export function useBlockedPeople() {
  return useQuery({
    queryKey: moderationQueryKeys.blocked,
    queryFn: ({ signal }) => fetchBlockedPeople(signal),
  });
}

/** Lifts a block and reloads what the blocked person's content had left out. */
export function useUnblockPerson() {
  const queryClient = useQueryClient();
  const { showError, showToast } = useToast();

  return useMutation({
    mutationFn: unblockPerson,
    onSuccess: () => {
      void queryClient.invalidateQueries();
      showToast('Pessoa desbloqueada.', 'success');
    },
    onError: () => showError('Não foi possível desbloquear. Tente de novo.'),
  });
}
