export const moderationQueryKeys = {
  blocked: ['moderation', 'blocked'] as const,
  blockedPage: (page: number, pageSize: number) => ['moderation', 'blocked', page, pageSize] as const,
};
