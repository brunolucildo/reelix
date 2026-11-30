/**
 * The only links the app opens from outside (spec 0029, R3): `reelix://...` from a message, an
 * e-mail or a notification. Everything is validated against a short allow-list; a link that is not
 * in the table, or has a malformed parameter, never reaches a screen.
 */
export const NOT_FOUND_LINK_PATH = '/link-invalido';

const PROVIDERS = new Set(['tmdb', 'omdb']);
const CONTENT_TYPES = new Set(['movie', 'series']);
const EXTERNAL_ID = /^[A-Za-z0-9_-]{1,40}$/;
const GUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;
const SCHEME = /^([a-z][a-z0-9+.-]*):\/\//i;

export type ResolvedLink =
  /** A screen the link opens: title, profile, Social or notifications. */
  | { kind: 'destination'; path: string }
  /** The authentication callback; the credentials in the query or fragment are kept as they came. */
  | { kind: 'auth'; path: string }
  /** The bare app link: nothing to open. */
  | { kind: 'root'; path: '/' };

function decodeSegment(segment: string): string | null {
  try {
    const decoded = decodeURIComponent(segment);
    return decoded.includes('/') || decoded.includes('\\') || decoded === '.' || decoded === '..' ? null : decoded;
  } catch {
    return null;
  }
}

function splitLink(input: string): { segments: string[]; rest: string } | null {
  const trimmed = input.trim();
  let remainder: string;
  const scheme = SCHEME.exec(trimmed);
  if (scheme) {
    const afterScheme = trimmed.slice(scheme[0].length);
    if (/^https?$/i.test(scheme[1])) {
      const firstSlash = afterScheme.search(/[/?#]/);
      remainder = firstSlash === -1 ? '' : afterScheme.slice(firstSlash);
    } else {
      remainder = afterScheme;
    }
  } else if (trimmed === '' || trimmed.startsWith('/')) {
    remainder = trimmed;
  } else {
    return null;
  }

  const restStart = remainder.search(/[?#]/);
  const pathPart = restStart === -1 ? remainder : remainder.slice(0, restStart);
  const rest = restStart === -1 ? '' : remainder.slice(restStart);
  const segments: string[] = [];
  for (const raw of pathPart.split('/')) {
    if (raw === '') {
      continue;
    }
    const decoded = decodeSegment(raw);
    if (decoded === null || decoded === '') {
      return null;
    }
    segments.push(decoded);
  }

  return { segments, rest };
}

/** The internal route a link points to, or `null` when it is not allowed. */
export function resolveDeepLink(input: string | null | undefined): ResolvedLink | null {
  if (input === null || input === undefined) {
    return null;
  }
  const link = splitLink(input);
  if (!link) {
    return null;
  }

  const { segments, rest } = link;
  const [first, second, third, fourth] = segments;
  if (segments.length === 0) {
    return { kind: 'root', path: '/' };
  }
  if (segments.length === 1 && (first === 'social' || first === 'notifications')) {
    return { kind: 'destination', path: `/${first}` };
  }
  if (segments.length === 2 && first === 'auth' && second === 'callback') {
    return { kind: 'auth', path: `/auth/callback${rest}` };
  }
  if (
    segments.length === 4 &&
    first === 'title' &&
    PROVIDERS.has(second) &&
    CONTENT_TYPES.has(third) &&
    EXTERNAL_ID.test(fourth)
  ) {
    return { kind: 'destination', path: `/title/${second}/${third}/${fourth}` };
  }
  if (segments.length === 2 && first === 'social-profile' && GUID.test(second)) {
    return { kind: 'destination', path: `/social-profile/${second.toLowerCase()}` };
  }

  return null;
}

/** The path the router should open for an incoming system link (`+native-intent`). */
export function redirectIncomingLink(path: string): string {
  if (/^[a-z][a-z0-9+.-]*:\/\/expo-development-client/i.test(path.trim())) {
    return '/';
  }

  return resolveDeepLink(path)?.path ?? NOT_FOUND_LINK_PATH;
}
