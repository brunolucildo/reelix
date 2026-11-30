import type { z } from 'zod';

import { ApiContractError, ApiError, ApiNetworkError } from '@/lib/api-error';
import { apiUrl } from '@/services/api-url';
import { supabase } from '@/services/supabase';

export type ApiRequestOptions = {
  method?: 'GET' | 'POST' | 'PUT' | 'DELETE';
  /** Serialized as JSON; omit it for requests without a body. */
  body?: unknown;
  signal?: AbortSignal;
  /**
   * How long to wait for the API before giving up (default 20 s). Without it a host that does not reply
   * (a wrong address, a firewall) can hold a request for minutes, and a screen waiting for it stays
   * on its loading state.
   */
  timeoutMs?: number;
};

/** The longest a request may take; a slow catalog answer is a few seconds, so this only catches a dead connection. */
export const DEFAULT_REQUEST_TIMEOUT_MS = 20_000;

type ProblemDetails = { title?: unknown; detail?: unknown; code?: unknown };

function isAbortError(error: unknown): boolean {
  return error instanceof Error && error.name === 'AbortError';
}

async function readProblem(response: Response): Promise<ApiError> {
  let problem: ProblemDetails = {};
  try {
    problem = (await response.json()) as ProblemDetails;
  } catch {
    // The response can be empty or non-JSON; ApiError falls back to a safe message.
  }
  return new ApiError(
    response.status,
    typeof problem?.title === 'string' ? problem.title : null,
    typeof problem?.detail === 'string' ? problem.detail : null,
    typeof problem?.code === 'string' ? problem.code : null,
  );
}

/**
 * The only function that talks to the Reelix API: attaches the Supabase bearer token,
 * parses ProblemDetails into ApiError and validates every successful body with zod.
 */
export async function httpRequest<T>(
  path: string,
  schema: z.ZodType<T>,
  options: ApiRequestOptions = {},
): Promise<T> {
  const { data, error } = await supabase.auth.getSession();
  if (error) {
    throw error;
  }
  if (!data.session) {
    throw new ApiError(401);
  }

  const accessToken = data.session.access_token;
  const controller = new AbortController();
  let timedOut = false;
  const timer = setTimeout(() => {
    timedOut = true;
    controller.abort();
  }, options.timeoutMs ?? DEFAULT_REQUEST_TIMEOUT_MS);
  const cancel = () => controller.abort();
  if (options.signal?.aborted) {
    cancel();
  } else {
    options.signal?.addEventListener('abort', cancel);
  }

  try {
    return await send(path, schema, options, accessToken, controller.signal, () => timedOut);
  } finally {
    clearTimeout(timer);
    options.signal?.removeEventListener('abort', cancel);
  }
}

async function send<T>(
  path: string,
  schema: z.ZodType<T>,
  options: ApiRequestOptions,
  accessToken: string,
  signal: AbortSignal,
  hasTimedOut: () => boolean,
): Promise<T> {
  const hasBody = options.body !== undefined;
  let response: Response;
  try {
    response = await fetch(new URL(path, apiUrl), {
      method: options.method ?? 'GET',
      signal,
      headers: {
        Accept: 'application/json',
        ...(hasBody ? { 'Content-Type': 'application/json' } : {}),
        Authorization: `Bearer ${accessToken}`,
      },
      ...(hasBody ? { body: JSON.stringify(options.body) } : {}),
    });
  } catch (fetchError) {
    // The timeout is a network failure; a cancel by the caller stays an abort.
    throw isAbortError(fetchError) && !hasTimedOut() ? fetchError : new ApiNetworkError();
  }

  if (!response.ok) {
    throw await readProblem(response);
  }

  let payload: unknown;
  if (response.status !== 204) {
    try {
      payload = await response.json();
    } catch {
      throw new ApiContractError();
    }
  }

  const result = schema.safeParse(payload);
  if (!result.success) {
    throw new ApiContractError();
  }
  return result.data;
}
