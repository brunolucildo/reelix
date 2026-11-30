import { z } from 'zod';

import { httpRequest } from '@/lib/http-client';

export type ReportTargetType = 'comment' | 'profile' | 'rating';

/** The reasons of a report, in the order the sheet lists them (spec 0030, R1). */
export const REPORT_REASONS = [
  { value: 'spam', label: 'Spam ou propaganda' },
  { value: 'harassment', label: 'Assédio ou ofensa' },
  { value: 'inappropriate', label: 'Conteúdo impróprio' },
  { value: 'spoiler', label: 'Spoiler sem aviso' },
  { value: 'other', label: 'Outro motivo' },
] as const;

export type ReportReason = (typeof REPORT_REASONS)[number]['value'];

/** The longest optional text of a report; the API refuses more (spec 0030, R1). */
export const REPORT_DETAILS_MAX_LENGTH = 300;

const reportCreatedSchema = z.object({ id: z.string().uuid(), ownerAccountId: z.string().uuid() });

const blockedPersonSchema = z.object({
  accountId: z.string().uuid(),
  displayName: z.string(),
  avatarKey: z.string().nullable().optional(),
  blockedAt: z.string().datetime({ offset: true }),
});

export type ReportCreated = z.infer<typeof reportCreatedSchema>;
export type BlockedPerson = z.infer<typeof blockedPersonSchema>;

export type ReportInput = {
  targetType: ReportTargetType;
  /** The comment or rating id, or the account id of the profile owner. */
  targetId: string;
  reason: ReportReason;
  details?: string;
};

export async function reportContent(input: ReportInput): Promise<ReportCreated> {
  const details = input.details?.trim();
  return httpRequest('/api/v1/reports', reportCreatedSchema, {
    method: 'POST',
    body: { targetType: input.targetType, targetId: input.targetId, reason: input.reason, details: details || null },
  });
}

const blockedPeoplePageSchema = z.object({
  items: z.array(blockedPersonSchema),
  page: z.number().int().positive(),
  pageSize: z.number().int().positive(),
  totalCount: z.number().int().nonnegative(),
});

export type BlockedPeoplePage = z.infer<typeof blockedPeoplePageSchema>;

/** One page of the people the caller blocked, newest first (spec 0033, R2). */
export async function fetchBlockedPeople(page: number, pageSize: number, signal?: AbortSignal): Promise<BlockedPeoplePage> {
  const query = new URLSearchParams({ page: String(page), pageSize: String(pageSize) });
  return httpRequest(`/api/v1/blocks?${query}`, blockedPeoplePageSchema, { signal });
}

export async function blockPerson(accountId: string): Promise<void> {
  await httpRequest(`/api/v1/blocks/${accountId}`, z.void(), { method: 'PUT' });
}

export async function unblockPerson(accountId: string): Promise<void> {
  await httpRequest(`/api/v1/blocks/${accountId}`, z.void(), { method: 'DELETE' });
}
