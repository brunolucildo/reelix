import { ApiError } from '@/lib/api-error';
import { createQueryClient } from '@/lib/query/create-query-client';

describe('createQueryClient', () => {
  beforeEach(() => jest.useFakeTimers());
  afterEach(() => jest.useRealTimers());

  it('ends the session once when a query answers 401, without retrying it', async () => {
    const onUnauthorized = jest.fn();
    const client = createQueryClient(onUnauthorized);
    const queryFn = jest.fn().mockRejectedValue(new ApiError(401));

    await client.fetchQuery({ queryKey: ['me'], queryFn }).catch(() => undefined);
    jest.runAllTimers();

    expect(queryFn).toHaveBeenCalledTimes(1);
    expect(onUnauthorized).toHaveBeenCalledTimes(1);
  });

  it('reports a 401 from a mutation too', async () => {
    const onUnauthorized = jest.fn();
    const client = createQueryClient(onUnauthorized);

    await client
      .getMutationCache()
      .build(client, { mutationFn: () => Promise.reject(new ApiError(401)) })
      .execute(undefined)
      .catch(() => undefined);
    jest.runAllTimers();

    expect(onUnauthorized).toHaveBeenCalledTimes(1);
  });

  it('retries any other failure once and keeps the session', async () => {
    const onUnauthorized = jest.fn();
    const client = createQueryClient(onUnauthorized);
    client.setDefaultOptions({ queries: { ...client.getDefaultOptions().queries, retryDelay: 0 } });
    const queryFn = jest.fn().mockRejectedValue(new ApiError(500));

    const result = client.fetchQuery({ queryKey: ['feed'], queryFn }).catch(() => 'failed');
    await jest.runAllTimersAsync();

    await expect(result).resolves.toBe('failed');
    expect(queryFn).toHaveBeenCalledTimes(2);
    expect(onUnauthorized).not.toHaveBeenCalled();
  });
});
