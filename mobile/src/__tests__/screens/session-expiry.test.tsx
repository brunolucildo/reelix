import { QueryClientProvider, useQuery } from '@tanstack/react-query';
import { render, screen, waitFor } from '@testing-library/react-native';
import { Text } from 'react-native';

import { ApiError } from '@/lib/api-error';
import { createQueryClient } from '@/lib/query/create-query-client';
import { notifyUnauthorized } from '@/lib/query/unauthorized-listener';
import { AuthProvider, useAuthSession } from '@/providers/auth-provider';
import { SessionExpiryListener } from '@/providers/session-expiry-listener';
import { ToastProvider } from '@/providers/toast-provider';
import { signInTestUser, supabase } from '@/test-utils/supabase-mock';
import { errorToastText } from '@/test-utils/toast';

/** Two screens' worth of queries failing with 401 at once, and who is signed in. */
function TwoFailingQueries() {
  const signedIn = useAuthSession().session !== null;
  useQuery({ queryKey: ['a'], queryFn: () => Promise.reject(new ApiError(401)) });
  useQuery({ queryKey: ['b'], queryFn: () => Promise.reject(new ApiError(401)) });
  return <Text>{signedIn ? 'Com sessão' : 'Sem sessão'}</Text>;
}

describe('a 401 anywhere', () => {
  it('ends the session once, says so in a toast and leaves the user signed out', async () => {
    signInTestUser();
    const client = createQueryClient(notifyUnauthorized);

    await render(
      <QueryClientProvider client={client}>
        <ToastProvider>
          <AuthProvider>
            <SessionExpiryListener />
            <TwoFailingQueries />
          </AuthProvider>
        </ToastProvider>
      </QueryClientProvider>,
    );

    await waitFor(() => expect(errorToastText()).toMatch(/Sua sessão expirou/));
    expect(supabase.auth.signOut).toHaveBeenCalledTimes(1);
    expect(supabase.auth.signOut).toHaveBeenCalledWith({ scope: 'local' });
    expect(screen.getByText('Sem sessão')).toBeOnTheScreen();
    client.clear();
  });
});
