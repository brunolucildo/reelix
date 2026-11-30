import { redirectIncomingLink } from '@/lib/deep-links';

/**
 * Every link that opens the app from outside passes here first (spec 0029, R3): only the links in
 * the allow-list (`@/lib/deep-links`) reach a screen; anything else opens the not found screen.
 */
export function redirectSystemPath({ path }: { path: string; initial: boolean }): string {
  try {
    return redirectIncomingLink(path);
  } catch {
    return '/';
  }
}
