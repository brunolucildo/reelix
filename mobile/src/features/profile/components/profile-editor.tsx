import { zodResolver } from '@hookform/resolvers/zod';
import { usePreventRemove, useRouter } from 'expo-router';
import { useEffect, useRef, useState } from 'react';
import { useForm, useWatch } from 'react-hook-form';
import { StyleSheet, View } from 'react-native';

import { ScreenHeader } from '@/components/navigation/screen-header';
import { Button, ConfirmDialog, ListRow, Screen, SectionHeader, Text, UserAvatar } from '@/components/ui';
import type { ProfileData } from '@/features/profile/api/profile-api';
import { AvatarPicker } from '@/features/profile/components/avatar-picker';
import { PrivacyToggles } from '@/features/profile/components/privacy-toggles';
import { ProfileInfoFields } from '@/features/profile/components/profile-info-fields';
import { useSaveProfile } from '@/features/profile/hooks/use-save-profile';
import {
  profileFormSchema,
  toProfileFormValues,
  type ProfileFormValues,
} from '@/features/profile/schemas';
import { getInitials } from '@/lib/format';
import { dimensions, spacing } from '@/theme/tokens';

/**
 * Profile form: avatar, name and bio, privacy switches and a link to the catalog preferences.
 * Leaving with unsaved changes asks first.
 */
export function ProfileEditor({ initialProfile }: { initialProfile: ProfileData }) {
  const router = useRouter();
  const save = useSaveProfile();
  const [feedback, setFeedback] = useState<string | null>(null);
  const [leaving, setLeaving] = useState(false);
  const [discarding, setDiscarding] = useState(false);
  const repeatLeave = useRef<(() => void) | null>(null);
  const form = useForm<ProfileFormValues>({
    resolver: zodResolver(profileFormSchema),
    defaultValues: toProfileFormValues(initialProfile),
  });
  const displayName = useWatch({ control: form.control, name: 'displayName' });
  const avatarKey = useWatch({ control: form.control, name: 'avatarKey' });
  const avatarName = displayName || getInitials(displayName, 'R');
  const clearFeedback = () => setFeedback(null);
  const { errors, isDirty } = form.formState;

  usePreventRemove(isDirty && !discarding && !save.isPending, ({ repeat }) => {
    repeatLeave.current = repeat;
    setLeaving(true);
  });

  useEffect(() => {
    if (discarding && repeatLeave.current) {
      const repeat = repeatLeave.current;
      repeatLeave.current = null;
      repeat();
    }
  }, [discarding]);

  const submit = form.handleSubmit((values) => {
    setFeedback(null);
    save.mutate({
      ...values,
      displayName: values.displayName.trim() || null,
      biography: values.biography.trim() || null,
    }, {
      onSuccess: (saved) => {
        form.reset(toProfileFormValues(saved));
        setFeedback('Perfil salvo.');
      },
    });
  });

  return (
    <Screen gap="large">
      <ScreenHeader title="Editar perfil" back />

      <View style={styles.identity}>
        <UserAvatar name={avatarName} avatarKey={avatarKey} size={dimensions.avatarSize} />
        <Text variant="bodySmall" tone="secondary" style={styles.grow}>
          Seu nome e avatar aparecem para seus amigos.
        </Text>
      </View>

      <View style={styles.section}>
        <SectionHeader title="Avatar" />
        <AvatarPicker
          name={avatarName}
          selectedKey={avatarKey}
          disabled={save.isPending}
          onSelect={(key) => {
            form.setValue('avatarKey', key, { shouldDirty: true });
            clearFeedback();
          }}
        />
      </View>

      <View style={styles.section}>
        <SectionHeader title="Nome e bio" />
        <ProfileInfoFields
          control={form.control}
          onChange={clearFeedback}
          error={errors.displayName?.message ?? errors.biography?.message}
        />
      </View>

      <View style={styles.section}>
        <SectionHeader title="Privacidade" />
        <PrivacyToggles control={form.control} onChange={clearFeedback} />
      </View>

      <View>
        <ListRow
          label="Gêneros e títulos favoritos"
          onPress={() => router.push({ pathname: '/onboarding', params: { edit: '1' } })}
        />
      </View>

      {feedback ? (
        <Text accessibilityLiveRegion="polite" variant="bodySmall" weight="semiBold" tone="success">
          {feedback}
        </Text>
      ) : null}
      <Button label="Salvar perfil" loading={save.isPending} onPress={() => void submit()} />

      <ConfirmDialog
        visible={leaving}
        title="Sair sem salvar?"
        description="As mudanças no seu perfil serão perdidas."
        confirmLabel="Sair sem salvar"
        cancelLabel="Continuar editando"
        destructive
        onConfirm={() => {
          setLeaving(false);
          setDiscarding(true);
        }}
        onCancel={() => {
          repeatLeave.current = null;
          setLeaving(false);
        }}
      />
    </Screen>
  );
}

const styles = StyleSheet.create({
  identity: { flexDirection: 'row', alignItems: 'center', gap: spacing.medium },
  grow: { flex: 1 },
  section: { gap: spacing.medium },
});
