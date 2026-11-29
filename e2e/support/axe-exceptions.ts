/**
 * Named exceptions to the accessibility check (spec 0023, R10): each one says which axe rule, on
 * which screen, why, and who removes it. Spec 0024 fixed the ones measured in 2026-11-29, so the list
 * is empty; a new entry needs a reason and the spec that removes it, and an entry that no longer
 * happens fails the test.
 */
export type AxeException = { rule: string; screen: string; reason: string; owner: string };

export const AXE_EXCEPTIONS: AxeException[] = [];
