import { z } from 'zod';

import { httpRequest } from '@/lib/http-client';

const accountSchema = z.object({
  id: z.string().uuid(),
  email: z.string().email().nullable(),
  createdAt: z.string().datetime({ offset: true }),
  /** When the account will be deleted for good; null when no deletion is pending. */
  deletionScheduledFor: z.string().datetime({ offset: true }).nullable(),
});

const deletionSchema = z.object({ scheduledFor: z.string().datetime({ offset: true }) });

export type AuthenticatedAccount = z.infer<typeof accountSchema>;

/**
 * The root of the app waits for this read before showing anything (a deactivated account sees only the
 * pending deletion screen), so it gives up sooner than the other requests: a screen that spins for
 * minutes on a dead connection is worse than a screen that opens and shows its own error.
 */
export const ACCOUNT_READ_TIMEOUT_MS = 8_000;

export async function fetchAuthenticatedAccount(signal?: AbortSignal): Promise<AuthenticatedAccount> {
  return httpRequest('/api/v1/auth/me', accountSchema, { signal, timeoutMs: ACCOUNT_READ_TIMEOUT_MS });
}

/** Schedules the deletion 14 days ahead; the API needs a sign-in from the last five minutes. */
export async function requestAccountDeletion(): Promise<{ scheduledFor: string }> {
  return httpRequest('/api/v1/account/deletion', deletionSchema, { method: 'POST' });
}

export async function cancelAccountDeletion(): Promise<void> {
  await httpRequest('/api/v1/account/deletion/cancel', z.void(), { method: 'POST' });
}

/** Everything Reelix keeps about the caller, as the JSON the API builds. */
export async function exportAccountData(): Promise<Record<string, unknown>> {
  return httpRequest('/api/v1/account/export', z.record(z.string(), z.unknown()));
}
