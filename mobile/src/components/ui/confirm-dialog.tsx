import { useEffect, useRef, type ComponentRef } from 'react';
import { StyleSheet, View } from 'react-native';

import { Button } from '@/components/ui/button';
import { ModalDialog } from '@/components/ui/modal-dialog';
import { Text } from '@/components/ui/text';
import { spacing } from '@/theme/tokens';

type Props = {
  visible: boolean;
  title: string;
  description: string;
  /** Names the action ("Excluir avaliação"), never a bare "OK". */
  confirmLabel: string;
  cancelLabel?: string;
  /** Destructive actions render the confirm button with the `error` treatment. */
  destructive?: boolean;
  onConfirm: () => void;
  onCancel: () => void;
  /** While true the dialog cannot be dismissed and the confirm button shows a spinner. */
  busy?: boolean;
};

/**
 * Confirmation for consequential actions; the only confirmation pattern of the app (the native alert
 * does nothing on React Native Web). Focus starts on cancel. Cancel, a tap on the scrim or Android
 * back close it (blocked while `busy`); confirm runs `onConfirm` and the caller closes it when done.
 */
export function ConfirmDialog({
  visible,
  title,
  description,
  confirmLabel,
  cancelLabel = 'Cancelar',
  destructive = false,
  onConfirm,
  onCancel,
  busy = false,
}: Props) {
  const cancelRef = useRef<ComponentRef<typeof View>>(null);

  useEffect(() => {
    if (!visible) return;
    const frame = requestAnimationFrame(() => cancelRef.current?.focus?.());
    return () => cancelAnimationFrame(frame);
  }, [visible]);

  return (
    <ModalDialog visible={visible} title={title} onClose={onCancel} busy={busy}>
      <Text tone="secondary">{description}</Text>
      <View style={styles.actions}>
        <Button ref={cancelRef} label={cancelLabel} variant="secondary" disabled={busy} onPress={onCancel} />
        <Button label={confirmLabel} variant={destructive ? 'destructive' : 'primary'} loading={busy} onPress={onConfirm} />
      </View>
    </ModalDialog>
  );
}

const styles = StyleSheet.create({
  actions: { gap: spacing.small },
});
