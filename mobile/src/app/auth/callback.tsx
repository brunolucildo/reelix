import { useEffect, useRef, useState } from 'react';
import * as Linking from 'expo-linking';
import { router, useLocalSearchParams } from 'expo-router';

import { LoadingState } from '@/components/ui/loading-state';
import { AuthScreen } from '@/features/auth/components/auth-screen';
import { AuthLink } from '@/features/auth/components/auth-link';
import { useAuthSession } from '@/providers/auth-provider';
import { useToast } from '@/providers/toast-provider';
import { supabase } from '@/services/supabase';

function parseUrl(value: string | null): URL | null {
  try {
    return value ? new URL(value) : null;
  } catch {
    return null;
  }
}

function getParameter(url: URL | null, name: string): string | null {
  if (!url) {
    return null;
  }

  const queryValue = url.searchParams.get(name);
  if (queryValue) {
    return queryValue;
  }

  return new URLSearchParams(url.hash.replace(/^#/, '')).get(name);
}

function getEmailOtpType(
  value: string | null,
): 'signup' | 'invite' | 'magiclink' | 'recovery' | 'email_change' | 'email' | null {
  switch (value) {
    case 'signup':
    case 'invite':
    case 'magiclink':
    case 'recovery':
    case 'email_change':
    case 'email':
      return value;
    default:
      return null;
  }
}

export default function AuthCallbackScreen() {
  const params = useLocalSearchParams<{
    code?: string | string[];
    flow?: string | string[];
    token_hash?: string | string[];
    type?: string | string[];
    access_token?: string | string[];
    refresh_token?: string | string[];
    error?: string | string[];
    error_code?: string | string[];
  }>();
  const incomingUrl = Linking.useLinkingURL();
  const { session } = useAuthSession();
  const [error, setError] = useState<string | null>(null);
  const [recoveryReady, setRecoveryReady] = useState(false);
  const recoveryEventSeen = useRef(false);
  const { showError } = useToast();
  const first = (value: string | string[] | undefined) =>
    Array.isArray(value) ? value[0] : value;

  useEffect(() => {
    const {
      data: { subscription },
    } = supabase.auth.onAuthStateChange((event) => {
      if (event === 'PASSWORD_RECOVERY') {
        recoveryEventSeen.current = true;
        setRecoveryReady(true);
      }
    });

    return () => subscription.unsubscribe();
  }, []);

  useEffect(() => {
    if (recoveryReady && session) {
      router.replace('/auth/reset-password');
    }
  }, [recoveryReady, session]);

  useEffect(() => {
    let active = true;

    const completeAuthentication = async () => {
      try {
        const url = parseUrl(incomingUrl);
        const code = getParameter(url, 'code') ?? first(params.code);
        const tokenHash = getParameter(url, 'token_hash') ?? first(params.token_hash);
        const otpType = getEmailOtpType(getParameter(url, 'type') ?? first(params.type) ?? null);
        const accessToken = getParameter(url, 'access_token') ?? first(params.access_token);
        const refreshToken = getParameter(url, 'refresh_token') ?? first(params.refresh_token);
        const flow = getParameter(url, 'flow') ?? first(params.flow);
        const linkError =
          getParameter(url, 'error') ??
          first(params.error) ??
          getParameter(url, 'error_code') ??
          first(params.error_code);

        if (linkError) {
          throw new Error('The authentication link is invalid or expired.');
        }

        if (code) {
          const { error: exchangeError } = await supabase.auth.exchangeCodeForSession(code);
          if (exchangeError) {
            throw exchangeError;
          }
        } else if (tokenHash && otpType) {
          const { error: verifyError } = await supabase.auth.verifyOtp({
            token_hash: tokenHash,
            type: otpType,
          });
          if (verifyError) {
            throw verifyError;
          }
        } else if (accessToken && refreshToken) {
          const { error: sessionError } = await supabase.auth.setSession({
            access_token: accessToken,
            refresh_token: refreshToken,
          });
          if (sessionError) {
            throw sessionError;
          }
        } else {
          throw new Error('The authentication link does not contain a supported credential.');
        }

        if (active) {
          if (flow === 'recovery' || otpType === 'recovery' || recoveryEventSeen.current) {
            setRecoveryReady(true);
          } else {
            router.replace('/');
          }
        }
      } catch {
        if (active) {
          const message = 'Este link de autenticação é inválido ou expirou. Solicite um novo link e tente novamente.';
          setError(message);
          showError(message);
        }
      }
    };

    void completeAuthentication();

    return () => {
      active = false;
    };
  }, [incomingUrl, params.access_token, params.code, params.error, params.error_code, params.flow, params.refresh_token, params.token_hash, params.type, showError]);

  // Where "Pedir novo link" leads: the screen that sent the e-mail (spec 0029, R2).
  const requestedFlow = first(params.flow) ?? getParameter(parseUrl(incomingUrl), 'flow');
  const newLinkHref = requestedFlow === 'recovery' ? '/forgot-password' : requestedFlow === 'signup' ? '/sign-up' : null;

  return (
    <AuthScreen
      title={error ? 'Link indisponível.' : 'Confirmando seu acesso.'}
      subtitle={error ? 'Solicite um novo link para continuar com segurança.' : 'Estamos validando o link com segurança.'}
    >
      {error ? (
        <>
          {newLinkHref ? <AuthLink href={newLinkHref} label="Pedir novo link" /> : null}
          <AuthLink href="/" label="Voltar para entrar" />
        </>
      ) : (
        <LoadingState label="Validando o link" />
      )}
    </AuthScreen>
  );
}
