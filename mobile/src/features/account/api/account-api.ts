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

export async function fetchAuthenticatedAccount(): Promise<AuthenticatedAccount> {
  return httpRequest('/api/v1/auth/me', accountSchema);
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
