import { useAccount } from '@/features/account/hooks/use-account';

/**
 * The root of the app waits for the first read of the account before it shows anything (a deactivated
 * account sees only the pending deletion screen). It waits **once**: a later refetch of the same query
 * (another screen mounting `useAccount` after a failed first read puts the query back to `pending`)
 * must not take the navigator down, because remounting it throws away the current screen and the
 * user lands on a route that no longer exists (spec 0032).
 *
 * "The first read is done" comes from the query itself: it keeps the time of its last success or
 * failure through a refetch, and the cache is cleared on sign out.
 */
export function useAccountGate(signedIn: boolean) {
  const account = useAccount(signedIn);
  const firstReadDone = account.dataUpdatedAt > 0 || account.errorUpdatedAt > 0;

  return { account, waiting: signedIn && account.isPending && !firstReadDone };
}
