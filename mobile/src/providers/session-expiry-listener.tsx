import { useEffect } from 'react';

import { SESSION_EXPIRED_MESSAGE } from '@/lib/api-error';
import { setUnauthorizedListener } from '@/lib/query/unauthorized-listener';
import { useAuthSession } from '@/providers/auth-provider';
import { useToast } from '@/providers/toast-provider';

/**
 * The single handler of global 401s (mounted under the auth and toast providers): ends the
 * local session once and says why. Stack.Protected then sends the user back to sign-in.
 */
export function SessionExpiryListener() {
  const { expireSession } = useAuthSession();
  const { showError } = useToast();

  useEffect(() => {
    setUnauthorizedListener(() => {
      if (expireSession()) {
        showError(SESSION_EXPIRED_MESSAGE);
      }
    });
    return () => setUnauthorizedListener(null);
  }, [expireSession, showError]);

  return null;
}
