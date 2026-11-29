import { zodResolver } from '@hookform/resolvers/zod';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { View } from 'react-native';

import { AuthInput } from '@/features/auth/components/auth-input';
import { AuthLink } from '@/features/auth/components/auth-link';
import { FormMessage } from '@/features/auth/components/form-message';
import { Button } from '@/components/ui/button';
import { useToast } from '@/providers/toast-provider';
import { signUpSchema, type SignUpValues } from '@/features/auth/schemas';
import { getAuthFailureMessage } from '@/services/auth-errors';
import { createAuthRedirectUrl } from '@/services/auth-redirect';
import { supabase } from '@/services/supabase';
import { spacing } from '@/theme/tokens';

export function SignUpForm() {
  const { showError } = useToast();
  const [successMessage, setSuccessMessage] = useState<string | null>(null);
  const form = useForm<SignUpValues>({
    resolver: zodResolver(signUpSchema),
    defaultValues: { email: '', password: '' },
  });

  const submit = form.handleSubmit(async ({ email, password }) => {
    setSuccessMessage(null);

    try {
      const { error } = await supabase.auth.signUp({
        email: email.trim(),
        password,
        options: {
          emailRedirectTo: createAuthRedirectUrl('signup'),
        },
      });

      if (error) {
        showError(
          getAuthFailureMessage(
            error,
            'Não foi possível concluir o cadastro com esses dados. Confira as informações e tente novamente.',
          ),
        );
        return;
      }

      setSuccessMessage(
        'Se os dados puderem ser usados para criar uma conta, enviaremos as instruções de confirmação para o e-mail informado.',
      );
    } catch (error) {
      showError(getAuthFailureMessage(error, 'Não foi possível concluir o cadastro agora. Tente novamente.'));
    }
  });

  return (
    <View style={{ gap: spacing.medium }}>
      <AuthInput control={form.control} label="E-mail" name="email" placeholder="voce@exemplo.com" autoComplete="email" autoCapitalize="none" keyboardType="email-address" textContentType="emailAddress" />
      <AuthInput control={form.control} label="Senha (mínimo 8 caracteres)" name="password" placeholder="Crie uma senha" autoComplete="new-password" autoCapitalize="none" textContentType="newPassword" secureTextEntry returnKeyType="done" />
      {successMessage ? <FormMessage message={successMessage} tone="success" /> : null}
      <Button label="Criar conta" loading={form.formState.isSubmitting} onPress={() => void submit()} />
      <AuthLink href="/" label="Já tem conta? Entrar" />
    </View>
  );
}
