import { act, waitFor } from '@testing-library/react-native';

import { useAccount } from '@/features/account/hooks/use-account';
import { useAccountGate } from '@/features/account/hooks/use-account-gate';
import { failNetwork, onRequest, resetFakeFetch } from '@/test-utils/fake-fetch';
import { renderHookWithProviders } from '@/test-utils/render';

const ME = { id: '0b9f3c1e-6d7a-4f0e-8a51-2f6b8d3c9e47', email: 'ana@example.com', createdAt: '2030-01-10T12:00:00+00:00', deletionScheduledFor: null };

describe('useAccountGate', () => {
  it('waits for the first read and then lets the app open', async () => {
    onRequest('GET', '/api/v1/auth/me', { body: ME });

    const { result } = await renderHookWithProviders(() => useAccountGate(true));

    await waitFor(() => expect(result.current.waiting).toBe(false));
    expect(result.current.account.data?.id).toBe(ME.id);
  });

  it('does not wait at all while signed out', async () => {
    const { result } = await renderHookWithProviders(() => useAccountGate(false), { signedIn: false });

    expect(result.current.waiting).toBe(false);
  });

  it('opens the app after a failed first read', async () => {
    failNetwork();

    const { result } = await renderHookWithProviders(() => useAccountGate(true));

    await waitFor(() => expect(result.current.waiting).toBe(false));
    expect(result.current.account.isError).toBe(true);
  });

  it('does not close the app again when another screen refetches the failed query', async () => {
    failNetwork();
    const { result } = await renderHookWithProviders(() => ({ gate: useAccountGate(true), other: useAccount(true) }));
    await waitFor(() => expect(result.current.gate.waiting).toBe(false));

    // A screen mounting `useAccount` refetches a query that failed without data: it goes back to pending.
    resetFakeFetch();
    onRequest('GET', '/api/v1/auth/me', { body: ME });
    await act(async () => {
      void result.current.other.refetch();
    });

    expect(result.current.gate.waiting).toBe(false);
    await waitFor(() => expect(result.current.gate.account.data?.id).toBe(ME.id));
  });
});
