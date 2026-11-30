import { Platform, Share } from 'react-native';

/**
 * Gives the user a JSON file: a download on web, the system share sheet on Android and iOS (the text
 * itself, named by `fileName`). It lives in `services` because it touches platform APIs.
 */
export async function shareJsonFile(fileName: string, text: string): Promise<void> {
  if (Platform.OS === 'web') {
    const url = URL.createObjectURL(new Blob([text], { type: 'application/json' }));
    const link = document.createElement('a');
    link.href = url;
    link.download = fileName;
    document.body.appendChild(link);
    link.click();
    link.remove();
    URL.revokeObjectURL(url);
    return;
  }

  await Share.share({ title: fileName, message: text });
}
