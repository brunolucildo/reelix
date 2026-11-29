import { getAuthFailureMessage } from '@/services/auth-errors';

const withCode = (code: string) => Object.assign(new Error('auth error'), { code });

describe('getAuthFailureMessage', () => {
  const fallback = 'Não foi possível entrar.';

  it.each([
    [new TypeError('Failed to fetch'), 'Não foi possível conectar ao serviço de autenticação. Verifique sua conexão e tente novamente.'],
    [new Error('Request timeout'), 'Não foi possível conectar ao serviço de autenticação. Verifique sua conexão e tente novamente.'],
    [Object.assign(new Error('Too many'), { status: 429 }), 'O limite de tentativas foi atingido. Aguarde antes de solicitar outro link.'],
    [withCode('weak_password'), 'A senha não atende aos requisitos de segurança do projeto. Escolha outra senha e tente novamente.'],
    [withCode('same_password'), 'A nova senha deve ser diferente da senha atual.'],
    [withCode('session_expired'), 'Sua sessão de recuperação expirou. Solicite um novo link para redefinir a senha.'],
    [withCode('session_not_found'), 'Sua sessão de recuperação expirou. Solicite um novo link para redefinir a senha.'],
    [withCode('otp_expired'), 'Sua sessão de recuperação expirou. Solicite um novo link para redefinir a senha.'],
  ])('translates %p', (error, message) => {
    expect(getAuthFailureMessage(error, fallback)).toBe(message);
  });

  it('falls back for any other failure', () => {
    expect(getAuthFailureMessage(withCode('invalid_credentials'), fallback)).toBe(fallback);
    expect(getAuthFailureMessage('unknown', fallback)).toBe(fallback);
  });
});
