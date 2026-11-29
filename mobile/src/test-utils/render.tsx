/**
 * Renders a component or hook the way the app does (spec 0022, R4): a fresh QueryClient per test
 * (no retries, no shared cache), the real ToastProvider (assert toasts by role and text) and the
 * real AuthProvider over the fake Supabase session.
 */
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render, renderHook } from '@testing-library/react-native';
import type { ReactElement, ReactNode } from 'react';

import { AuthProvider } from '@/providers/auth-provider';
import { ToastProvider } from '@/providers/toast-provider';
import { signInTestUser } from '@/test-utils/supabase-mock';

type Options = {
  /** Start signed in (default) or signed out. */
  signedIn?: boolean;
  queryClient?: QueryClient;
};

const clients = new Set<QueryClient>();

/**
 * No retries and no garbage-collection timers (`gcTime: Infinity`), so a finished test leaves
 * no pending timer behind; `clearTestQueryClients` empties every client after each test.
 */
export function createTestQueryClient(): QueryClient {
  const client = new QueryClient({
    defaultOptions: {
      queries: { retry: false, gcTime: Infinity, staleTime: 0 },
      mutations: { retry: false, gcTime: Infinity },
    },
  });
  clients.add(client);
  return client;
}

export function clearTestQueryClients(): void {
  clients.forEach((client) => client.clear());
  clients.clear();
}

function setup({ signedIn = true, queryClient = createTestQueryClient() }: Options) {
  if (signedIn) {
    signInTestUser();
  }

  function Providers({ children }: { children: ReactNode }) {
    return (
      <QueryClientProvider client={queryClient}>
        <ToastProvider>
          <AuthProvider>{children}</AuthProvider>
        </ToastProvider>
      </QueryClientProvider>
    );
  }

  return { queryClient, Providers };
}

export async function renderWithProviders(ui: ReactElement, options: Options = {}) {
  const { queryClient, Providers } = setup(options);
  const result = await render(ui, { wrapper: Providers });
  return { ...result, queryClient };
}

export async function renderHookWithProviders<Result>(hook: () => Result, options: Options = {}) {
  const { queryClient, Providers } = setup(options);
  const result = await renderHook(hook, { wrapper: Providers });
  return { ...result, queryClient };
}
