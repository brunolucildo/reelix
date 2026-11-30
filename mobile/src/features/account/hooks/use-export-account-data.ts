import { useMutation } from '@tanstack/react-query';

import { exportAccountData } from '@/features/account/api/account-api';
import { isApiError, toUserMessage } from '@/lib/api-error';
import { useToast } from '@/providers/toast-provider';
import { shareJsonFile } from '@/services/share-json-file';

const RATE_LIMITED_MESSAGE = 'Você exportou várias vezes. Tente de novo em uma hora.';

/** Downloads the export from the API and hands the JSON to the system (share sheet or download). */
export function useExportAccountData() {
  const { showError, showToast } = useToast();

  return useMutation({
    mutationFn: async () => {
      const data = await exportAccountData();
      const day = new Date().toISOString().slice(0, 10);
      await shareJsonFile(`reelix-meus-dados-${day}.json`, JSON.stringify(data, null, 2));
    },
    onSuccess: () => showToast('Seus dados foram exportados.', 'success'),
    onError: (error) => {
      showError(isApiError(error) && error.status === 429 ? RATE_LIMITED_MESSAGE : toUserMessage(error, 'Não foi possível exportar seus dados. Tente novamente.'));
    },
  });
}
