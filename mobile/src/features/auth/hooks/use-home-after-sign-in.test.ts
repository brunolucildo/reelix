import { renderHook } from '@testing-library/react-native';

import { useHomeAfterSignIn } from '@/features/auth/hooks/use-home-after-sign-in';
import { mockRouter, resetRouter, setPathname } from '@/test-utils/router-mock';

describe('useHomeAfterSignIn', () => {
  beforeEach(() => resetRouter());

  it.each(['/', '/sign-up', '/forgot-password'])('sends a new session on %s to the Home', async (path) => {
    setPathname(path);
    const hook = await renderHook(({ signedIn }: { signedIn: boolean }) => useHomeAfterSignIn(signedIn), { initialProps: { signedIn: false } });

    await hook.rerender({ signedIn: true });

    expect(mockRouter.replace).toHaveBeenCalledTimes(1);
    expect(mockRouter.replace).toHaveBeenCalledWith('/home');
  });

  it('leaves the other routes alone: deep links, the auth callback and password recovery', async () => {
    for (const path of ['/title/tmdb/movie/1', '/auth/callback', '/auth/reset-password', '/notifications']) {
      setPathname(path);
      const hook = await renderHook(({ signedIn }: { signedIn: boolean }) => useHomeAfterSignIn(signedIn), { initialProps: { signedIn: false } });
      await hook.rerender({ signedIn: true });
      hook.unmount();
    }

    expect(mockRouter.replace).not.toHaveBeenCalled();
  });

  it('does nothing while signed out or when signing out', async () => {
    setPathname('/');
    const hook = await renderHook(({ signedIn }: { signedIn: boolean }) => useHomeAfterSignIn(signedIn), { initialProps: { signedIn: true } });

    await hook.rerender({ signedIn: false });

    expect(mockRouter.replace).not.toHaveBeenCalled();
  });
});
