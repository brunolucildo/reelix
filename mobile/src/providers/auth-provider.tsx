import type { Session } from '@supabase/supabase-js';
import {
  createContext,
  type PropsWithChildren,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useRef,
  useState,
} from 'react';
import { useQueryClient } from '@tanstack/react-query';

import { isAccountPendingDeletionError } from '@/lib/api-error';
import { supabase } from '@/services/supabase';
import { revokeRegisteredPushDevice } from '@/services/push-registration';

type AuthContextValue = {
  session: Session | null;
  isLoading: boolean;
  initializationError: string | null;
  retryInitialization: () => void;
  signOut: () => Promise<void>;
  /** Ends the local session after a 401. Returns false when it was already ended. */
  expireSession: () => boolean;
};

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: PropsWithChildren) {
  const queryClient = useQueryClient();
  const [session, setSession] = useState<Session | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [initializationError, setInitializationError] = useState<string | null>(null);
  const [attempt, setAttempt] = useState(0);
  const sessionRef = useRef<Session | null>(null);

  useEffect(() => {
    sessionRef.current = session;
  }, [session]);

  useEffect(() => {
    let active = true;

    const {
      data: { subscription },
    } = supabase.auth.onAuthStateChange((_event, nextSession) => {
      if (active) {
        setSession(nextSession);
      }
    });

    const restoreSession = async () => {
      try {
        const { data, error } = await supabase.auth.getSession();
        if (error) {
          throw error;
        }
        if (active) {
          setSession(data.session);
        }
      } catch {
        if (active) {
          setInitializationError(
            'Não foi possível restaurar sua sessão. Verifique a conexão ou o armazenamento seguro e tente novamente.',
          );
        }
      } finally {
        if (active) {
          setIsLoading(false);
        }
      }
    };

    void restoreSession();

    return () => {
      active = false;
      subscription.unsubscribe();
    };
  }, [attempt]);

  const retryInitialization = useCallback(() => {
    setInitializationError(null);
    setIsLoading(true);
    setAttempt((current) => current + 1);
  }, []);

  const signOut = useCallback(async () => {
    let signOutError: Error | null = null;
    let pushCleanupError: Error | null = null;
    if (session?.user.id) {
      try {
        await revokeRegisteredPushDevice(session.user.id);
      } catch (error) {
        // A deactivated account cannot call the API; its devices are erased with the account.
        if (!isAccountPendingDeletionError(error)) {
          pushCleanupError = error instanceof Error ? error : new Error('Push cleanup failed.');
        }
      }
    }

    try {
      const { error } = await supabase.auth.signOut({ scope: 'local' });
      if (error) {
        signOutError = error;
      }
    } catch (error) {
      signOutError = error instanceof Error ? error : new Error('Logout failed.');
    } finally {
      setSession(null);
      queryClient.clear();
    }

    if (signOutError) {
      throw signOutError;
    }
    if (pushCleanupError) {
      throw new Error(
        'Você saiu da conta, mas não foi possível revogar o dispositivo para notificações push.',
      );
    }
  }, [queryClient, session?.user.id]);

  const expireSession = useCallback(() => {
    if (sessionRef.current === null) {
      return false;
    }

    // Local only: revoking the push device would call the API again and answer 401 again.
    sessionRef.current = null;
    setSession(null);
    queryClient.clear();
    void supabase.auth.signOut({ scope: 'local' }).catch(() => undefined);
    return true;
  }, [queryClient]);

  const value = useMemo(
    () => ({
      session,
      isLoading,
      initializationError,
      retryInitialization,
      signOut,
      expireSession,
    }),
    [expireSession, initializationError, isLoading, retryInitialization, session, signOut],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuthSession(): AuthContextValue {
  const context = useContext(AuthContext);
  if (!context) {
    throw new Error('useAuthSession must be used inside AuthProvider.');
  }

  return context;
}

/** Id of the signed-in account, or null while the session is gone (one frame during sign-out). */
export function useViewerId(): string | null {
  return useAuthSession().session?.user.id ?? null;
}
