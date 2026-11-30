import { randomBytes } from 'node:crypto';

/**
 * Where the E2E stack listens (spec 0023, R2). The API never uses 5035 (the developer API) and
 * the web app uses 8087, an origin the E2E host allows. The JWT secret is random per run; the
 * config is loaded by the runner and by every worker, so it is generated once and inherited.
 */
process.env.E2E_JWT_SECRET ??= randomBytes(32).toString('hex');
/** The owner's key for the administrative moderation routes (spec 0030), random per run as well. */
process.env.E2E_ADMIN_KEY ??= randomBytes(32).toString('hex');

export const apiPort = Number(process.env.E2E_API_PORT ?? 5135);
export const webPort = Number(process.env.E2E_WEB_PORT ?? 8087);
/**
 * The app runs as a production web build, which only accepts an HTTPS API, so the E2E host listens
 * on HTTPS with the .NET development certificate (the browser and the test requests accept it).
 */
export const apiOrigin = `https://localhost:${apiPort}`;
export const webOrigin = `http://localhost:${webPort}`;
/** Supabase is simulated by the API host's address: anything that escapes interception stays local. */
export const supabaseUrl = apiOrigin;
/** Public values baked into the web build (EXPO_PUBLIC_* is public by definition). */
export const appEnv = {
  EXPO_NO_DOTENV: '1',
  EXPO_PUBLIC_API_URL: apiOrigin,
  EXPO_PUBLIC_SUPABASE_URL: supabaseUrl,
  EXPO_PUBLIC_SUPABASE_PUBLISHABLE_KEY: 'sb_publishable_e2e',
};
export const jwtSecret = process.env.E2E_JWT_SECRET;
export const adminKey = process.env.E2E_ADMIN_KEY ?? '';
