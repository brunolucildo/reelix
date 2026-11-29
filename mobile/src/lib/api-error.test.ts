import {
  ApiContractError,
  ApiError,
  ApiNetworkError,
  CONTRACT_ERROR_MESSAGE,
  isUnauthorizedError,
  NETWORK_ERROR_MESSAGE,
  REQUEST_FAILED_MESSAGE,
  SESSION_EXPIRED_MESSAGE,
  toUserMessage,
} from '@/lib/api-error';

describe('ApiError', () => {
  it('uses detail, then title, then a safe message per status', () => {
    expect(new ApiError(400, 'Título', 'Detalhe').message).toBe('Detalhe');
    expect(new ApiError(404, 'Título').message).toBe('Título');
    expect(new ApiError(401).message).toBe(SESSION_EXPIRED_MESSAGE);
    expect(new ApiError(500).message).toBe(REQUEST_FAILED_MESSAGE);
  });

  it('recognises only a 401 ApiError as unauthorized', () => {
    expect(isUnauthorizedError(new ApiError(401))).toBe(true);
    expect(isUnauthorizedError(new ApiError(403))).toBe(false);
    expect(isUnauthorizedError(new Error('401'))).toBe(false);
  });
});

describe('toUserMessage', () => {
  it('never shows a status code or server text to the user', () => {
    expect(toUserMessage(new ApiError(500, 'Internal Server Error', 'stack trace'), 'Não foi possível salvar.')).toBe(
      'Não foi possível salvar.',
    );
  });

  it('keeps the specific pt-BR messages for session, network and contract failures', () => {
    expect(toUserMessage(new ApiError(401), 'x')).toBe(SESSION_EXPIRED_MESSAGE);
    expect(toUserMessage(new ApiNetworkError(), 'x')).toBe(NETWORK_ERROR_MESSAGE);
    expect(toUserMessage(new ApiContractError(), 'x')).toBe(CONTRACT_ERROR_MESSAGE);
  });
});
