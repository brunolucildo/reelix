#!/usr/bin/env node
// Counts, per persistence module, the DbSets of OTHER modules referenced by its code
// (gate G3 of spec 0016, reused by spec 0021). Ownership follows ARCHITECTURE.md §4.2.
// Usage: node dbsets-by-module.mjs [--json] [--strict]
//   --strict exits 1 when a pair outside the documented exceptions exists.
import { readdirSync, readFileSync, statSync } from 'node:fs';
import { join, relative, sep } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = join(fileURLToPath(new URL('.', import.meta.url)), '..', '..', '..', '..');
const persistence = join(root, 'backend', 'Reelix.Infrastructure', 'Persistence');

// DbSet -> owner modules (E2: user_favorite_titles is shared by Users and Lists).
const owners = {
  UserAccounts: ['Authentication'],
  UserProfiles: ['Users'],
  UserPreferences: ['Users'],
  UserGenrePreferences: ['Users'],
  UserFavoriteTitles: ['Users', 'Lists'],
  TrackingRecords: ['Tracking'],
  UserWatchlistTitles: ['Lists'],
  UserCustomLists: ['Lists'],
  UserCustomListTitles: ['Lists'],
  ExternalCatalogReferences: ['Catalog'],
  CatalogReferenceGenres: ['Catalog'],
  CatalogEpisodeSeries: ['Catalog'],
  UserRatings: ['Ratings'],
  UserComments: ['Ratings'],
  FriendRelationships: ['Social'],
  SocialEvents: ['Social'],
  NotificationPreferences: ['Notifications'],
  NotificationDevices: ['Notifications'],
  UserNotifications: ['Notifications'],
  NotificationDeliveries: ['Notifications'],
  ProcessedNotificationEvents: ['Notifications'],
  AchievementDefinitions: ['Gamification'],
  UserAchievements: ['Gamification'],
  GamificationPreferences: ['Gamification'],
};

// Entity type of each DbSet, so `dbContext.Set<Entity>()` counts like the property.
const entities = {
  UserAccounts: 'UserAccount',
  UserProfiles: 'UserProfile',
  UserPreferences: 'UserPreferences',
  UserGenrePreferences: 'UserGenrePreference',
  UserFavoriteTitles: 'UserFavoriteTitle',
  TrackingRecords: 'TrackingRecord',
  UserWatchlistTitles: 'UserWatchlistTitle',
  UserCustomLists: 'UserCustomList',
  UserCustomListTitles: 'UserCustomListTitle',
  ExternalCatalogReferences: 'ExternalCatalogReference',
  CatalogReferenceGenres: 'CatalogReferenceGenre',
  CatalogEpisodeSeries: 'CatalogEpisodeSeries',
  UserRatings: 'UserRating',
  UserComments: 'UserComment',
  FriendRelationships: 'FriendRelationship',
  SocialEvents: 'SocialEvent',
  NotificationPreferences: 'NotificationPreferences',
  NotificationDevices: 'NotificationDevice',
  UserNotifications: 'UserNotification',
  NotificationDeliveries: 'NotificationDelivery',
  ProcessedNotificationEvents: 'ProcessedNotificationEvent',
  AchievementDefinitions: 'AchievementDefinition',
  UserAchievements: 'UserAchievement',
  GamificationPreferences: 'GamificationPreferences',
};

// Documented exceptions: "Module->DbSet" (E1: the social_events outbox read by Notifications, ADR 0007).
const exceptions = new Set(['Notifications->SocialEvents']);

function walk(directory) {
  return readdirSync(directory).flatMap((name) => {
    const path = join(directory, name);
    if (statSync(path).isDirectory()) {
      return name === 'Migrations' ? [] : walk(path);
    }
    return path.endsWith('.cs') ? [path] : [];
  });
}

const pairs = new Map();
for (const file of walk(persistence)) {
  const parts = relative(persistence, file).split(sep);
  if (parts.length < 2) {
    continue; // ReelixDbContext.cs itself declares every set
  }
  const module = parts[0];
  const text = readFileSync(file, 'utf8');
  for (const [set, setOwners] of Object.entries(owners)) {
    if (setOwners.includes(module)) {
      continue;
    }
    const matches = text.match(new RegExp(`\\.${set}\\b|\\bSet<${entities[set]}>\\(`, 'g'));
    if (!matches) {
      continue;
    }
    const key = `${module}->${set}`;
    const entry = pairs.get(key) ?? { module, set, references: 0, files: new Set(), allowed: exceptions.has(key) };
    entry.references += matches.length;
    entry.files.add(relative(root, file).split(sep).join('/'));
    pairs.set(key, entry);
  }
}

const rows = [...pairs.values()]
  .sort((a, b) => a.module.localeCompare(b.module) || a.set.localeCompare(b.set))
  .map((entry) => ({ ...entry, files: [...entry.files] }));
const references = rows.reduce((sum, row) => sum + row.references, 0);
const violations = rows.filter((row) => !row.allowed);

if (process.argv.includes('--json')) {
  console.log(JSON.stringify({ pairs: rows.length, references, violations: violations.length, rows }, null, 2));
} else {
  console.log(`pairs: ${rows.length} · references: ${references} · outside exceptions: ${violations.length}`);
  for (const row of rows) {
    console.log(`${row.allowed ? 'allowed ' : 'VIOLATION'} ${row.module} -> ${row.set} (${row.references}) ${row.files.join(', ')}`);
  }
}

if (process.argv.includes('--strict') && violations.length > 0) {
  process.exit(1);
}
