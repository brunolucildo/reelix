import { useMutation, useQueryClient } from '@tanstack/react-query';

import { requestAccountDeletion } from '@/features/account/api/account-api';
import { accountQueryKeys } from '@/features/account/query-keys';
import type { AuthenticatedAccount } from '@/features/account/api/account-api';
import { useAuthSession } from '@/providers/auth-provider';
import { supabase } from '@/services/supabase';

/** The typed failure of a wrong password: shown inline in the dialog, never as a toast. */
export class WrongPasswordError extends Error {
  constructor() {
    super('Senha incorreta.');
    Object.setPrototypeOf(this, new.target.prototype);
    this.name = 'WrongPasswordError';
  }
}

/**
 * Asks Supabase for a fresh sign-in with the password (the API only accepts a sign-in from the last
 * five minutes), then schedules the deletion. A wrong password schedules nothing.
 */
export function useDeleteAccount() {
  const queryClient = useQueryClient();
  const { session } = useAuthSession();

  return useMutation({
    mutationFn: async (password: string) => {
      const email = session?.user.email;
      if (!email) {
        throw new Error('Não foi possível confirmar a sua conta. Saia e entre de novo.');
      }

      const { error } = await supabase.auth.signInWithPassword({ email, password });
      if (error) {
        const status = (error as { status?: number }).status;
        if (status === 400 || (error as { code?: string }).code === 'invalid_credentials') {
          throw new WrongPasswordError();
        }
        throw error;
      }

      return requestAccountDeletion();
    },
    onSuccess: ({ scheduledFor }) => {
      queryClient.setQueryData<AuthenticatedAccount | undefined>(accountQueryKeys.me, (current) =>
        current ? { ...current, deletionScheduledFor: scheduledFor } : current,
      );
      void queryClient.invalidateQueries({ queryKey: accountQueryKeys.me });
    },
  });
}
