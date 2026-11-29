/**
 * The network of the tests (spec 0022, R5): a table of routes answered by a fake `fetch`. A
 * request without a registered route is recorded and fails the test in `afterEach`, so nothing
 * can reach a real host and no call goes unnoticed. No mock library is needed.
 */
export type FakeResponse = {
  status?: number;
  /** JSON body; a string is sent as-is (use it for non-JSON bodies). */
  body?: unknown;
};

type Handler = FakeResponse | ((request: FakeRequest) => FakeResponse);

export type FakeRequest = {
  method: string;
  url: URL;
  headers: Record<string, string>;
  body: unknown;
};

const routes = new Map<string, Handler[]>();
const requests: FakeRequest[] = [];
const unexpected: string[] = [];
let failure: Error | null = null;

const key = (method: string, path: string) => `${method.toUpperCase()} ${path}`;

/**
 * Registers the answer for `METHOD /path` (path with its query string, if the call has one).
 * Several answers for the same route are used in order; the last one repeats.
 */
export function onRequest(method: string, path: string, response: Handler): void {
  const list = routes.get(key(method, path)) ?? [];
  list.push(response);
  routes.set(key(method, path), list);
}

/** Makes every request fail as if the device were offline. */
export function failNetwork(error = new TypeError('Network request failed')): void {
  failure = error;
}

/** Every request the code sent, in order. */
export function sentRequests(method?: string, path?: string): FakeRequest[] {
  return requests.filter(
    (request) =>
      (!method || request.method === method.toUpperCase()) &&
      (!path || `${request.url.pathname}${request.url.search}` === path),
  );
}

function headersOf(init: RequestInit | undefined): Record<string, string> {
  const result: Record<string, string> = {};
  new Headers(init?.headers).forEach((value, name) => {
    result[name.toLowerCase()] = value;
  });
  return result;
}

async function fakeFetch(input: RequestInfo | URL, init?: RequestInit): Promise<Response> {
  const url = new URL(input instanceof Request ? input.url : String(input));
  const method = (init?.method ?? 'GET').toUpperCase();
  const body = typeof init?.body === 'string' ? JSON.parse(init.body) : undefined;
  const request: FakeRequest = { method, url, headers: headersOf(init), body };
  requests.push(request);

  if (init?.signal?.aborted) {
    throw new DOMException('Aborted', 'AbortError');
  }
  if (failure) {
    throw failure;
  }

  const path = `${url.pathname}${url.search}`;
  const handlers = routes.get(key(method, path));
  if (!handlers || handlers.length === 0) {
    unexpected.push(`${method} ${url.toString()}`);
    throw new TypeError(`No fake route for ${method} ${path}`);
  }

  const handler = handlers.length > 1 ? handlers.shift()! : handlers[0];
  const response = typeof handler === 'function' ? handler(request) : handler;
  const status = response.status ?? 200;
  const text =
    response.body === undefined ? null : typeof response.body === 'string' ? response.body : JSON.stringify(response.body);
  return new Response(status === 204 ? null : text, {
    status,
    headers: typeof response.body === 'string' ? {} : { 'Content-Type': 'application/json' },
  });
}

export function installFakeFetch(): void {
  globalThis.fetch = fakeFetch as typeof fetch;
}

/** Clears the table and fails the finished test if it sent a request nobody expected. */
export function resetFakeFetch(): void {
  const leaked = [...unexpected];
  routes.clear();
  requests.length = 0;
  unexpected.length = 0;
  failure = null;
  if (leaked.length > 0) {
    throw new Error(`Requests without a fake route:\n${leaked.join('\n')}`);
  }
}
