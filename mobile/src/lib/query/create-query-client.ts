import { MutationCache, QueryCache, QueryClient } from '@tanstack/react-query';

import { accountQueryKeys } from '@/features/account/query-keys';
import { isAccountPendingDeletionError, isUnauthorizedError } from '@/lib/api-error';
import { staleTime } from '@/lib/query/stale-time';

/**
 * Creates the app QueryClient. A 401 from any query or mutation is reported once to
 * `onUnauthorized`, which ends the local session; 401 is never retried.
 */
export function createQueryClient(onUnauthorized: () => void): QueryClient {
  const handleError = (error: unknown) => {
    if (isAccountPendingDeletionError(error)) {
      // The account was deactivated elsewhere: re-read it so the pending screen takes over.
      void client.invalidateQueries({ queryKey: accountQueryKeys.me });
      return;
    }
    if (isUnauthorizedError(error)) {
      // Deferred so the cache is not cleared from inside its own error callback.
      setTimeout(onUnauthorized, 0);
    }
  };

  const client = new QueryClient({
    queryCache: new QueryCache({ onError: handleError }),
    mutationCache: new MutationCache({ onError: handleError }),
    defaultOptions: {
      queries: {
        retry: (failureCount, error) => !isUnauthorizedError(error) && failureCount < 1,
        staleTime: staleTime.default,
      },
    },
  });
  return client;
}
