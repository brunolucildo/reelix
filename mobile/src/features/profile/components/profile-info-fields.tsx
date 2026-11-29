import { type Control, Controller } from 'react-hook-form';

import { Input } from '@/components/ui/input';
import { Text } from '@/components/ui/text';
import {
  BIOGRAPHY_MAX,
  DISPLAY_NAME_MAX,
  type ProfileFormValues,
} from '@/features/profile/schemas';

type Props = {
  control: Control<ProfileFormValues>;
  /** Called after either field changes (clears the "Perfil atualizado" line). */
  onChange: () => void;
  /** First validation message of the form, shown inline under the fields. */
  error?: string;
};

/** Display name and biography inputs with character counters. */
export function ProfileInfoFields({ control, onChange, error }: Props) {
  return (
    <>
      <Controller
        control={control}
        name="displayName"
        render={({ field }) => (
          <Input
            label="Nome de exibição"
            autoCapitalize="words"
            maxLength={DISPLAY_NAME_MAX}
            onBlur={field.onBlur}
            onChangeText={(value) => {
              field.onChange(value);
              onChange();
            }}
            placeholder="Como você quer aparecer"
            value={field.value}
          />
        )}
      />
      <Controller
        control={control}
        name="biography"
        render={({ field }) => (
          <Input
            label="Biografia"
            maxLength={BIOGRAPHY_MAX}
            multiline
            onBlur={field.onBlur}
            onChangeText={(value) => {
              field.onChange(value);
              onChange();
            }}
            placeholder="Uma frase sobre você"
            value={field.value}
          />
        )}
      />
      {error ? (
        <Text accessibilityRole="alert" variant="caption" tone="warning">
          {error}
        </Text>
      ) : null}
    </>
  );
}
