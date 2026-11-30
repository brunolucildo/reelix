import { Platform, Share } from 'react-native';

export type ShareInviteResult = 'shared' | 'copied' | 'dismissed';

/**
 * Hands the invite text to the system share sheet; on the web, to the browser share dialog or, when
 * it does not exist, to the clipboard. It lives in `services` because it touches platform APIs.
 */
export async function shareInvite(message: string): Promise<ShareInviteResult> {
  if (Platform.OS === 'web') {
    if (typeof navigator.share === 'function') {
      try {
        await navigator.share({ text: message });
        return 'shared';
      } catch (error) {
        if (error instanceof DOMException && error.name === 'AbortError') {
          return 'dismissed';
        }
        throw error;
      }
    }

    await navigator.clipboard.writeText(message);
    return 'copied';
  }

  const result = await Share.share({ message });
  return result.action === Share.dismissedAction ? 'dismissed' : 'shared';
}
