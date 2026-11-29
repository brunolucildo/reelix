import { StyleSheet, Text } from 'react-native';

import { ModalDialog } from '@/components/ui/modal-dialog';
import { Button } from '@/components/ui/button';
import { colors, fontFamily, lineHeights, typography } from '@/theme/tokens';

type Props = {
  friend: { id: string; name: string } | null;
  isRemoving: boolean;
  onConfirm: (relationshipId: string) => void;
  onClose: () => void;
};

/** Confirmation before ending a friendship; keeps the shared history. */
export function RemoveFriendDialog({ friend, isRemoving, onConfirm, onClose }: Props) {
  return (
    <ModalDialog visible={friend !== null} title="Remover amizade?" onClose={onClose} busy={isRemoving}>
      <Text style={styles.text}>Você deixará de compartilhar atividades com {friend?.name}. O histórico de vocês não será apagado.</Text>
      <Button label="Remover amizade" loading={isRemoving} onPress={() => { if (friend) onConfirm(friend.id); }} />
      <Button label="Cancelar" variant="secondary" disabled={isRemoving} onPress={onClose} />
    </ModalDialog>
  );
}

const styles = StyleSheet.create({
  text: {
    color: colors.textSecondary,
    fontSize: typography.bodySmall,
    lineHeight: lineHeights.body,
    fontFamily: fontFamily.regular,
  },
});
