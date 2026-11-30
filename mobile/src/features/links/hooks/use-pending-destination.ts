import * as Linking from 'expo-linking';
import { useRouter } from 'expo-router';
import { useEffect, useRef } from 'react';

import { resolveDeepLink } from '@/lib/deep-links';

type Options = {
  signedIn: boolean;
  /** The stored session is still being read: the router opens the link itself once it is known. */
  loading: boolean;
  /** The account is deactivated (spec 0027): the pending destination is dropped, not opened. */
  blocked: boolean;
};

/**
 * Keeps, in memory only, the screen an outside link asked for while nobody is signed in, and opens
 * it once the person signs in (spec 0029, R7). It is dropped on sign out, after it is used and when
 * the account is deactivated; if the app closes before the sign in it is gone (nothing is saved).
 * A link that arrives while signed in is opened by the router and never stored here.
 */
export function usePendingDestination({ signedIn, loading, blocked }: Options): void {
  const router = useRouter();
  const url = Linking.useLinkingURL();
  const pending = useRef<string | null>(null);
  const handledUrl = useRef<string | null>(null);
  const wasSignedIn = useRef(signedIn);

  useEffect(() => {
    if (loading) {
      return;
    }
    if (signedIn) {
      // The router opens links by itself with a session; this one is not pending.
      handledUrl.current = url;
      return;
    }
    if (url === handledUrl.current) {
      return;
    }
    handledUrl.current = url;
    const link = resolveDeepLink(url);
    if (link?.kind === 'destination') {
      pending.current = link.path;
    }
  }, [loading, signedIn, url]);

  useEffect(() => {
    const justSignedOut = !signedIn && wasSignedIn.current;
    wasSignedIn.current = signedIn;

    if (justSignedOut || blocked) {
      pending.current = null;
      return;
    }
    if (signedIn && pending.current) {
      const destination = pending.current;
      pending.current = null;
      router.push(destination as Parameters<typeof router.push>[0]);
    }
  }, [blocked, router, signedIn]);
}
