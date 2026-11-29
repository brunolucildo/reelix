import { usePathname, useRouter } from 'expo-router';
import { useEffect, useRef } from 'react';

/** The signed-out screens: once a session exists none of them is reachable any more. */
const SIGNED_OUT_PATHS = new Set(['/', '/sign-up', '/forgot-password']);

/**
 * Opens the Home when a session appears on a signed-out screen (sign-in, or a stored session found
 * on start). Without it the protected stack falls back to the bare `(tabs)` group, which on web
 * becomes the URL `/(tabs)` and an "Unmatched Route" page (spec 0024, R1). Other routes (deep
 * links, the auth callback, password recovery) keep their own navigation.
 */
export function useHomeAfterSignIn(signedIn: boolean): void {
  const router = useRouter();
  const pathname = usePathname();
  const wasSignedIn = useRef(signedIn);

  useEffect(() => {
    if (signedIn && !wasSignedIn.current && SIGNED_OUT_PATHS.has(pathname)) {
      router.replace('/home');
    }
    wasSignedIn.current = signedIn;
  }, [pathname, router, signedIn]);
}
