import { emailSchema, resetPasswordSchema, signInSchema, signUpSchema } from '@/features/auth/schemas';

const firstMessage = (result: { success: boolean; error?: { issues: { message: string }[] } }) =>
  result.success ? null : result.error!.issues[0].message;

describe('auth form schemas', () => {
  it('trims and validates the e-mail', () => {
    expect(emailSchema.parse({ email: '  ana@example.com ' })).toEqual({ email: 'ana@example.com' });
    expect(firstMessage(emailSchema.safeParse({ email: 'ana' }))).toBe('Informe um e-mail válido.');
  });

  it('requires a password to sign in', () => {
    expect(firstMessage(signInSchema.safeParse({ email: 'ana@example.com', password: '' }))).toBe('Informe sua senha.');
  });

  it('requires at least 8 characters to sign up', () => {
    expect(firstMessage(signUpSchema.safeParse({ email: 'ana@example.com', password: '1234567' }))).toBe(
      'A senha deve ter pelo menos 8 caracteres.',
    );
    expect(signUpSchema.safeParse({ email: 'ana@example.com', password: '12345678' }).success).toBe(true);
  });

  it('requires the confirmation to match the new password', () => {
    const result = resetPasswordSchema.safeParse({ password: '12345678', confirmPassword: '12345679' });
    expect(result.success).toBe(false);
    expect(result.error!.issues[0]).toMatchObject({ path: ['confirmPassword'], message: 'As senhas não conferem.' });
  });
});
