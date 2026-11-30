import { useMutation } from '@tanstack/react-query';

import { reportContent } from '@/features/moderation/api/moderation-api';
import { isApiError } from '@/lib/api-error';
import { useToast } from '@/providers/toast-provider';

export const REPORT_LIMIT_MESSAGE = 'Você enviou muitas denúncias. Tente de novo mais tarde.';
export const REPORT_GONE_MESSAGE = 'Este conteúdo não está mais disponível para denunciar.';
export const REPORT_FAILED_MESSAGE = 'Não foi possível enviar a denúncia. Tente de novo.';

/** Sends a report; the sheet shows the next step, so success is only the toast (spec 0030, R16). */
export function useReportContent() {
  const { showError, showToast } = useToast();

  return useMutation({
    mutationFn: reportContent,
    onSuccess: () => showToast('Denúncia enviada. Obrigado.', 'success'),
    onError: (error) => {
      if (isApiError(error) && error.status === 429) {
        showError(REPORT_LIMIT_MESSAGE);
      } else if (isApiError(error) && error.status === 404) {
        showError(REPORT_GONE_MESSAGE);
      } else {
        showError(REPORT_FAILED_MESSAGE);
      }
    },
  });
}
