import { renderHook } from '@testing-library/react-native';
import * as Linking from 'expo-linking';

import { usePendingDestination } from '@/features/links/hooks/use-pending-destination';
import { mockRouter } from '@/test-utils/router-mock';

jest.mock('expo-linking', () => ({ ...jest.requireActual('expo-linking'), useLinkingURL: jest.fn() }));

const useLinkingURL = Linking.useLinkingURL as jest.Mock;
type Props = { signedIn: boolean; loading?: boolean; blocked?: boolean };

async function render(initial: Props) {
  return await renderHook((props: Props) => usePendingDestination({ loading: false, blocked: false, ...props }), {
    initialProps: initial,
  });
}

beforeEach(() => useLinkingURL.mockReset());

describe('usePendingDestination', () => {
  it('opens the screen of a link that arrived signed out once the person signs in', async () => {
    useLinkingURL.mockReturnValue('reelix://title/tmdb/movie/603');
    const { rerender } = await render({ signedIn: false });

    expect(mockRouter.push).not.toHaveBeenCalled();
    await rerender({ signedIn: true });

    expect(mockRouter.push).toHaveBeenCalledWith('/title/tmdb/movie/603');
    expect(mockRouter.push).toHaveBeenCalledTimes(1);
  });

  it('opens it once only', async () => {
    useLinkingURL.mockReturnValue('reelix://social');
    const { rerender } = await render({ signedIn: false });
    await rerender({ signedIn: true });
    await rerender({ signedIn: true, blocked: false });

    expect(mockRouter.push).toHaveBeenCalledTimes(1);
  });

  it('does not keep the destination after signing out', async () => {
    useLinkingURL.mockReturnValue('reelix://title/tmdb/movie/603');
    const { rerender } = await render({ signedIn: false });
    await rerender({ signedIn: true });
    mockRouter.push.mockClear();

    await rerender({ signedIn: false });
    await rerender({ signedIn: true });

    expect(mockRouter.push).not.toHaveBeenCalled();
  });

  it('leaves a link that arrived signed in to the router', async () => {
    useLinkingURL.mockReturnValue('reelix://title/tmdb/movie/603');
    const { rerender } = await render({ signedIn: true });
    await rerender({ signedIn: false });
    await rerender({ signedIn: true });

    expect(mockRouter.push).not.toHaveBeenCalled();
  });

  it('does not store a link while the session is still loading', async () => {
    useLinkingURL.mockReturnValue('reelix://title/tmdb/movie/603');
    const { rerender } = await render({ signedIn: false, loading: true });
    await rerender({ signedIn: true, loading: false });

    expect(mockRouter.push).not.toHaveBeenCalled();
  });

  it('drops the destination when the account has a deletion scheduled', async () => {
    useLinkingURL.mockReturnValue('reelix://social-profile/0b9f3c1e-6d7a-4f0e-8a51-2f6b8d3c9e47');
    const { rerender } = await render({ signedIn: false });
    await rerender({ signedIn: true, blocked: true });
    await rerender({ signedIn: true, blocked: false });

    expect(mockRouter.push).not.toHaveBeenCalled();
  });

  it('ignores the authentication callback, an invalid link and the app root', async () => {
    for (const link of ['reelix://auth/callback?code=a', 'reelix://settings', 'reelix://', null]) {
      useLinkingURL.mockReturnValue(link);
      const { rerender, unmount } = await render({ signedIn: false });
      await rerender({ signedIn: true });
      await unmount();
    }

    expect(mockRouter.push).not.toHaveBeenCalled();
  });
});
