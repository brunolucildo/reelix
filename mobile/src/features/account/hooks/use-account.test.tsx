import { waitFor } from '@testing-library/react-native';

import { ACCOUNT_READ_TIMEOUT_MS } from '@/features/account/api/account-api';
import { useAccount } from '@/features/account/hooks/use-account';
import { failNetwork, onRequest, sentRequests } from '@/test-utils/fake-fetch';
import { renderHookWithProviders } from '@/test-utils/render';

describe('useAccount', () => {
  it('reads the account once and exposes the pending deletion', async () => {
    onRequest('GET', '/api/v1/auth/me', {
      body: { id: '0b9f3c1e-6d7a-4f0e-8a51-2f6b8d3c9e47', email: 'ana@example.com', createdAt: '2030-01-10T12:00:00+00:00', deletionScheduledFor: null },
    });

    const { result } = await renderHookWithProviders(() => useAccount(true));

    await waitFor(() => expect(result.current.isSuccess).toBe(true));
    expect(result.current.data?.deletionScheduledFor).toBeNull();
  });

  it('lets the app open after one failed read, with no retry (the root gate waits for this)', async () => {
    failNetwork();

    const { result } = await renderHookWithProviders(() => useAccount(true));

    await waitFor(() => expect(result.current.isPending).toBe(false));
    expect(result.current.isError).toBe(true);
    expect(sentRequests('GET', '/api/v1/auth/me')).toHaveLength(1);
  });

  it('gives up on a connection that never answers after eight seconds', async () => {
    jest.useFakeTimers();
    jest.spyOn(globalThis, 'fetch').mockImplementation(
      (_input, init) =>
        new Promise((_resolve, reject) => {
          init?.signal?.addEventListener('abort', () => reject(Object.assign(new Error('aborted'), { name: 'AbortError' })));
        }),
    );
    try {
      const { result } = await renderHookWithProviders(() => useAccount(true));
      await jest.advanceTimersByTimeAsync(ACCOUNT_READ_TIMEOUT_MS - 1);
      expect(result.current.isPending).toBe(true);

      await jest.advanceTimersByTimeAsync(1);

      await waitFor(() => expect(result.current.isPending).toBe(false));
      expect(result.current.isError).toBe(true);
    } finally {
      jest.useRealTimers();
      jest.restoreAllMocks();
    }
  });
});
