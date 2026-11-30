import { waitFor } from '@testing-library/react-native';
import * as Notifications from 'expo-notifications';

import { useOpenNotification } from '@/features/notifications/hooks/use-open-notification';
import { onRequest, sentRequests } from '@/test-utils/fake-fetch';
import { mockRouter } from '@/test-utils/router-mock';
import { renderHookWithProviders } from '@/test-utils/render';

type Listener = (response: Notifications.NotificationResponse) => void;

const addListener = Notifications.addNotificationResponseReceivedListener as jest.Mock;
const lastResponse = Notifications.getLastNotificationResponseAsync as jest.Mock;
const ACCOUNT_ID = '0b9f3c1e-6d7a-4f0e-8a51-2f6b8d3c9e47';

function tap(data: Record<string, unknown> | undefined) {
  const listener = addListener.mock.calls.at(-1)?.[0] as Listener;
  listener({ notification: { request: { content: { data } } } } as unknown as Notifications.NotificationResponse);
}

describe('useOpenNotification', () => {
  it.each([
    ['/social', '/social'],
    ['/notifications', '/notifications'],
    ['reelix://title/tmdb/movie/603', '/title/tmdb/movie/603'],
    [`reelix://social-profile/${ACCOUNT_ID}`, `/social-profile/${ACCOUNT_ID}`],
  ])('opens %s from the tapped notification and marks it as read', async (deepLink, path) => {
    onRequest('PUT', '/api/v1/notifications/inbox/n-1/read', { status: 204 });
    await renderHookWithProviders(() => useOpenNotification(true));

    tap({ notificationId: 'n-1', deepLink });

    expect(mockRouter.push).toHaveBeenCalledWith(path);
    await waitFor(() => expect(sentRequests('PUT', '/api/v1/notifications/inbox/n-1/read')).toHaveLength(1));
  });

  it.each(['reelix://settings', '/qualquer/coisa', 42, undefined])(
    'opens the inbox when the link (%s) is not in the allow-list',
    async (deepLink) => {
      await renderHookWithProviders(() => useOpenNotification(true));

      tap({ deepLink });

      expect(mockRouter.push).toHaveBeenCalledWith('/notifications');
    },
  );

  it('opens the screen of the notification that started the app (cold start)', async () => {
    lastResponse.mockResolvedValueOnce({
      notification: { request: { content: { data: { deepLink: 'reelix://title/tmdb/series/1399' } } } },
    });

    await renderHookWithProviders(() => useOpenNotification(true));

    await waitFor(() => expect(mockRouter.push).toHaveBeenCalledWith('/title/tmdb/series/1399'));
  });

  it('does nothing while signed out', async () => {
    addListener.mockClear();
    await renderHookWithProviders(() => useOpenNotification(false), { signedIn: false });

    expect(addListener).not.toHaveBeenCalled();
  });
});
