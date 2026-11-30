import { useQuery } from '@tanstack/react-query';

import { fetchAuthenticatedAccount } from '@/features/account/api/account-api';
import { accountQueryKeys } from '@/features/account/query-keys';

/**
 * The caller's account: its `deletionScheduledFor` decides whether the app shows the pending
 * deletion screen. It fails silently: if `/auth/me` cannot be read the app keeps working.
 */
export function useAccount(enabled: boolean) {
  return useQuery({
    queryKey: accountQueryKeys.me,
    queryFn: fetchAuthenticatedAccount,
    enabled,
  });
}
