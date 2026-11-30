import { useQuery } from '@tanstack/react-query';

import { fetchAuthenticatedAccount } from '@/features/account/api/account-api';
import { accountQueryKeys } from '@/features/account/query-keys';

/**
 * The caller's account: its `deletionScheduledFor` decides whether the app shows the pending
 * deletion screen. It fails silently and fast (8 s, no retry): if `/auth/me` cannot be read the
 * app opens anyway and each screen reports its own failure.
 */
export function useAccount(enabled: boolean) {
  return useQuery({
    queryKey: accountQueryKeys.me,
    queryFn: ({ signal }) => fetchAuthenticatedAccount(signal),
    enabled,
    // No retry: the app opens as soon as the first read fails (spec 0031), and the screens show their own errors.
    retry: false,
  });
}
