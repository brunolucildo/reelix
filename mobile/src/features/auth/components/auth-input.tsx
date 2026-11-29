import { Controller, type Control, type FieldPath, type FieldValues } from 'react-hook-form';
import type { TextInputProps } from 'react-native';

import { Input } from '@/components/ui/input';

type AuthInputProps<TValues extends FieldValues> = {
  control: Control<TValues>;
  name: FieldPath<TValues>;
  label: string;
  placeholder?: string;
  autoComplete?: TextInputProps['autoComplete'];
  autoCapitalize?: TextInputProps['autoCapitalize'];
  keyboardType?: TextInputProps['keyboardType'];
  textContentType?: TextInputProps['textContentType'];
  secureTextEntry?: boolean;
  returnKeyType?: TextInputProps['returnKeyType'];
};

/** `react-hook-form` adapter over `Input` for the auth forms: binds value, blur and the field error. */
export function AuthInput<TValues extends FieldValues>({
  control,
  name,
  label,
  placeholder,
  autoComplete,
  autoCapitalize,
  keyboardType,
  textContentType,
  secureTextEntry = false,
  returnKeyType = 'next',
}: AuthInputProps<TValues>) {
  return (
    <Controller
      control={control}
      name={name}
      render={({ field, fieldState }) => (
        <Input
          ref={field.ref}
          label={label}
          value={typeof field.value === 'string' ? field.value : ''}
          onChangeText={field.onChange}
          onBlur={field.onBlur}
          error={fieldState.error?.message}
          placeholder={placeholder}
          autoComplete={autoComplete}
          autoCapitalize={autoCapitalize}
          autoCorrect={false}
          keyboardType={keyboardType}
          textContentType={textContentType}
          secureTextEntry={secureTextEntry}
          returnKeyType={returnKeyType}
        />
      )}
    />
  );
}
