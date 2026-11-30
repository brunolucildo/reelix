import type { ReactNode } from 'react';
import { KeyboardAvoidingView, Modal, Platform, Pressable, ScrollView, StyleSheet, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';

import { Icon } from '@/components/ui/icon';
import { Text } from '@/components/ui/text';
import { useReducedMotion } from '@/lib/use-reduced-motion';
import { ToastViewport } from '@/providers/toast-provider';
import { colors, dimensions, elevation, radii, spacing } from '@/theme/tokens';

type Props = {
  visible: boolean;
  title: string;
  onClose: () => void;
  busy?: boolean;
  children: ReactNode;
};

/**
 * Modal over a translucent scrim. Closes by the close button, a tap on the scrim or Android back,
 * unless `busy`. Renders its own `ToastViewport` because the native modal covers the provider's.
 */
export function ModalDialog({ visible, title, onClose, busy = false, children }: Props) {
  const reducedMotion = useReducedMotion();
  const close = () => {
    if (!busy) onClose();
  };
  return (
    // The label names the dialog for assistive technology (axe: aria-dialog-name); React Native Web hands it to the dialog element.
    <Modal aria-label={title} transparent animationType={reducedMotion ? 'none' : 'fade'} visible={visible} onRequestClose={close}>
      <SafeAreaView style={styles.overlay}>
        <Pressable
          accessibilityRole="button"
          accessibilityLabel="Fechar janela"
          disabled={busy}
          onPress={close}
          style={StyleSheet.absoluteFill}
        />
        <KeyboardAvoidingView
          behavior={Platform.OS === 'ios' ? 'padding' : 'height'}
          style={styles.container}
        >
          <View accessibilityViewIsModal style={styles.dialog}>
            <View style={styles.header}>
              <Text header variant="section" style={styles.title}>
                {title}
              </Text>
              <Pressable
                accessibilityRole="button"
                accessibilityLabel="Fechar janela"
                disabled={busy}
                onPress={close}
                style={styles.close}
              >
                <Icon name="close" />
              </Pressable>
            </View>
            <ScrollView keyboardShouldPersistTaps="handled" contentContainerStyle={styles.content}>
              {children}
            </ScrollView>
          </View>
        </KeyboardAvoidingView>
        <ToastViewport />
      </SafeAreaView>
    </Modal>
  );
}

const styles = StyleSheet.create({
  overlay: { flex: 1, justifyContent: 'center', padding: spacing.medium, backgroundColor: colors.overlayScrim },
  container: { width: '100%', maxWidth: dimensions.dialogMaxWidth, maxHeight: '100%', alignSelf: 'center' },
  dialog: { maxHeight: '100%', borderRadius: radii.medium, padding: spacing.medium, backgroundColor: colors.surface, ...elevation.overlay },
  header: { flexDirection: 'row', alignItems: 'center', gap: spacing.small, marginBottom: spacing.medium },
  title: { flex: 1, minWidth: 0 },
  close: { minWidth: dimensions.minimumTouchTarget, minHeight: dimensions.minimumTouchTarget, alignItems: 'center', justifyContent: 'center' },
  content: { gap: spacing.medium },
});
