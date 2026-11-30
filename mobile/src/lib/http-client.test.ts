import { z } from 'zod';

import { ApiContractError, ApiError, ApiNetworkError, NETWORK_ERROR_MESSAGE } from '@/lib/api-error';
import { httpRequest } from '@/lib/http-client';
import { apiUrl } from '@/services/api-url';
import { failNetwork, onRequest, sentRequests } from '@/test-utils/fake-fetch';
import { clearTestSession, signInTestUser, TEST_ACCESS_TOKEN } from '@/test-utils/supabase-mock';

const titleSchema = z.object({ id: z.string(), title: z.string() });

describe('httpRequest', () => {
  beforeEach(() => {
    signInTestUser();
  });

  it('uses the fixed test API, never the developer .env', () => {
    expect(apiUrl).toBe('http://localhost:5035');
  });

  it('sends the session bearer token and parses the body with the schema', async () => {
    onRequest('GET', '/api/v1/titles/1', { body: { id: '1', title: 'Duna' } });

    await expect(httpRequest('/api/v1/titles/1', titleSchema)).resolves.toEqual({ id: '1', title: 'Duna' });

    const [request] = sentRequests('GET', '/api/v1/titles/1');
    expect(request.headers.authorization).toBe(`Bearer ${TEST_ACCESS_TOKEN}`);
    expect(request.headers.accept).toBe('application/json');
    expect(request.headers['content-type']).toBeUndefined();
  });

  it('serializes a body as JSON with the matching content type', async () => {
    onRequest('PUT', '/api/v1/tracking/movies/1', { status: 204 });

    await httpRequest('/api/v1/tracking/movies/1', z.undefined(), { method: 'PUT', body: { watchedAt: '2030-06-15T10:00:00Z' } });

    const [request] = sentRequests('PUT');
    expect(request.headers['content-type']).toBe('application/json');
    expect(request.body).toEqual({ watchedAt: '2030-06-15T10:00:00Z' });
  });

  it('fails with 401 before calling the API when there is no session', async () => {
    clearTestSession();

    await expect(httpRequest('/api/v1/auth/me', titleSchema)).rejects.toMatchObject({ status: 401 });
    expect(sentRequests()).toHaveLength(0);
  });

  it('turns ProblemDetails into ApiError, preferring detail over title', async () => {
    onRequest('POST', '/api/v1/lists', { status: 400, body: { title: 'Solicitação inválida.', detail: 'O nome é obrigatório.' } });
    onRequest('GET', '/api/v1/lists/x', { status: 404, body: { title: 'Lista não encontrada.' } });

    const withDetail = await httpRequest('/api/v1/lists', titleSchema, { method: 'POST', body: {} }).catch((error) => error);
    const withTitle = await httpRequest('/api/v1/lists/x', titleSchema).catch((error) => error);

    expect(withDetail).toBeInstanceOf(ApiError);
    expect(withDetail).toMatchObject({ status: 400, message: 'O nome é obrigatório.' });
    expect(withTitle).toMatchObject({ status: 404, message: 'Lista não encontrada.' });
  });

  it('keeps the stable code of the problem, when it has one', async () => {
    onRequest('POST', '/api/v1/account/deletion', {
      status: 401,
      body: { title: 'Confirme sua senha', detail: 'Confirme sua senha de novo para continuar.', code: 'recent_login_required' },
    });
    onRequest('GET', '/api/v1/lists/x', { status: 404, body: { title: 'Lista não encontrada.' } });

    const coded = await httpRequest('/api/v1/account/deletion', titleSchema, { method: 'POST' }).catch((error) => error);
    const plain = await httpRequest('/api/v1/lists/x', titleSchema).catch((error) => error);

    expect(coded).toMatchObject({ status: 401, code: 'recent_login_required' });
    expect(plain.code).toBeNull();
  });

  it('keeps a safe message when the error body is not JSON', async () => {
    onRequest('GET', '/api/v1/social/feed', { status: 502, body: '<html>Bad gateway</html>' });

    const error = await httpRequest('/api/v1/social/feed', titleSchema).catch((caught) => caught);

    expect(error).toMatchObject({ status: 502, message: 'Não foi possível concluir a solicitação. Tente novamente.' });
  });

  it('accepts 204 without a body', async () => {
    onRequest('DELETE', '/api/v1/lists/1', { status: 204 });

    await expect(httpRequest('/api/v1/lists/1', z.undefined(), { method: 'DELETE' })).resolves.toBeUndefined();
  });

  it('rejects a body outside the schema as a contract error', async () => {
    onRequest('GET', '/api/v1/titles/2', { body: { id: 2 } });

    await expect(httpRequest('/api/v1/titles/2', titleSchema)).rejects.toBeInstanceOf(ApiContractError);
  });

  it('rejects a 2xx body that is not JSON as a contract error', async () => {
    onRequest('GET', '/api/v1/titles/3', { body: 'not json' });

    await expect(httpRequest('/api/v1/titles/3', titleSchema)).rejects.toBeInstanceOf(ApiContractError);
  });

  it('reports an unreachable API as a network error in pt-BR', async () => {
    failNetwork();

    const error = await httpRequest('/api/v1/titles/1', titleSchema).catch((caught) => caught);

    expect(error).toBeInstanceOf(ApiNetworkError);
    expect(error.message).toBe(NETWORK_ERROR_MESSAGE);
  });

  it('lets a cancelled request surface as AbortError', async () => {
    const controller = new AbortController();
    controller.abort();

    const error = await httpRequest('/api/v1/titles/1', titleSchema, { signal: controller.signal }).catch((caught) => caught);

    expect(error.name).toBe('AbortError');
  });
});

describe('httpRequest timeout (a stalled connection must not hang a screen)', () => {
  /** A fetch that never answers and only ends when its signal aborts, like a connection to a host that does not reply. */
  function hangingFetch() {
    return jest.spyOn(globalThis, 'fetch').mockImplementation(
      (_input, init) =>
        new Promise((_resolve, reject) => {
          const abort = () => {
            const error = new Error('aborted');
            error.name = 'AbortError';
            reject(error);
          };
          // Like the real fetch, a signal that is already aborted rejects at once.
          if (init?.signal?.aborted) {
            abort();
          } else {
            init?.signal?.addEventListener('abort', abort);
          }
        }),
    );
  }

  beforeEach(() => {
    jest.useFakeTimers();
    signInTestUser();
  });

  afterEach(() => {
    jest.useRealTimers();
    jest.restoreAllMocks();
  });

  it('gives up after 20 seconds and reports the network failure', async () => {
    hangingFetch();
    const request = httpRequest('/api/v1/titles/1', titleSchema);
    const outcome = request.then(() => null, (error: unknown) => error);

    await jest.advanceTimersByTimeAsync(19_999);
    let settled = false;
    void outcome.then(() => { settled = true; });
    await Promise.resolve();
    expect(settled).toBe(false);

    await jest.advanceTimersByTimeAsync(1);
    expect(await outcome).toBeInstanceOf(ApiNetworkError);
  });

  it('honors a shorter timeout asked by the caller', async () => {
    hangingFetch();
    const outcome = httpRequest('/api/v1/titles/1', titleSchema, { timeoutMs: 5_000 }).then(() => null, (error: unknown) => error);

    await jest.advanceTimersByTimeAsync(5_000);

    expect(await outcome).toBeInstanceOf(ApiNetworkError);
  });

  it('still lets the caller cancel: that is an abort, not a network failure', async () => {
    hangingFetch();
    const controller = new AbortController();
    const outcome = httpRequest('/api/v1/titles/1', titleSchema, { signal: controller.signal }).then(() => null, (error: unknown) => error);

    controller.abort();

    const error = await outcome;
    expect(error).not.toBeInstanceOf(ApiNetworkError);
    expect((error as Error).name).toBe('AbortError');
  });
});

