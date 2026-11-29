import { catalogQueryKeys } from '@/features/catalog/query-keys';
import { gamificationQueryKeys } from '@/features/gamification/query-keys';
import { listsQueryKeys } from '@/features/lists/query-keys';
import { notificationsQueryKeys } from '@/features/notifications/query-keys';
import { onboardingQueryKeys } from '@/features/onboarding/query-keys';
import { profileQueryKeys } from '@/features/profile/query-keys';
import { ratingsQueryKeys } from '@/features/ratings/query-keys';
import { socialQueryKeys } from '@/features/social/query-keys';
import { trackingQueryKeys } from '@/features/tracking/query-keys';

type Factory = Record<string, unknown>;

const modules: Record<string, Factory> = {
  catalog: catalogQueryKeys,
  gamification: gamificationQueryKeys,
  lists: listsQueryKeys,
  notifications: notificationsQueryKeys,
  onboarding: onboardingQueryKeys,
  profile: profileQueryKeys,
  ratings: ratingsQueryKeys,
  social: socialQueryKeys,
  tracking: trackingQueryKeys,
};

/** Every key a factory produces, calling functions with sample arguments. */
function keysOf(factory: Factory): unknown[][] {
  return Object.values(factory).map((entry) =>
    typeof entry === 'function' ? (entry as (...args: unknown[]) => unknown[])('id-1', 1, 'tmdb') : (entry as unknown[]),
  );
}

describe('query key factories', () => {
  it('return the same key for the same arguments', () => {
    expect(trackingQueryKeys.history(1, 20, 'movie')).toEqual(trackingQueryKeys.history(1, 20, 'movie'));
    expect(listsQueryKeys.customList('a', 2)).toEqual(listsQueryKeys.customList('a', 2));
    expect(listsQueryKeys.customList('a', 2)).not.toEqual(listsQueryKeys.customList('a', 3));
  });

  it('keep every module under roots no other module uses', () => {
    const rootsByModule = Object.fromEntries(
      Object.entries(modules).map(([name, factory]) => [name, new Set(keysOf(factory).map((key) => String(key[0])))]),
    );

    for (const [name, roots] of Object.entries(rootsByModule)) {
      for (const [other, otherRoots] of Object.entries(rootsByModule)) {
        if (other !== name) {
          expect([...roots].filter((root) => otherRoots.has(root))).toEqual([]);
        }
      }
    }
  });

  it('nest every module key under its "all" root, so invalidating the root reaches them', () => {
    for (const factory of [listsQueryKeys, socialQueryKeys, ratingsQueryKeys, gamificationQueryKeys, catalogQueryKeys]) {
      const root = (factory as { all: readonly string[] }).all[0];
      for (const key of keysOf(factory)) {
        expect(key[0]).toBe(root);
      }
    }
  });

  it('keep the home calendar outside the tracking root on purpose', () => {
    expect(trackingQueryKeys.calendarSeasons('s')[0]).toBe('calendar');
    expect(trackingQueryKeys.history(1, 20)[0]).toBe('tracking');
  });
});
