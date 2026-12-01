import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';

import { fetchBlockedPeople, unblockPerson } from '@/features/moderation/api/moderation-api';
import { moderationQueryKeys } from '@/features/moderation/query-keys';
import { useToast } from '@/providers/toast-provider';

export const BLOCKED_PEOPLE_PAGE_SIZE = 20;

/** One page of the people the caller blocked, newest first. */
export function useBlockedPeople(page: number) {
  return useQuery({
    queryKey: moderationQueryKeys.blockedPage(page, BLOCKED_PEOPLE_PAGE_SIZE),
    queryFn: ({ signal }) => fetchBlockedPeople(page, BLOCKED_PEOPLE_PAGE_SIZE, signal),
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
