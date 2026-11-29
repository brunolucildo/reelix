import { ConfirmDialog } from '@/components/ui/confirm-dialog';

type Props = {
  friend: { id: string; name: string } | null;
  isRemoving: boolean;
  onConfirm: (relationshipId: string) => void;
  onClose: () => void;
};

/** Confirmation before ending a friendship; keeps the shared history. */
export function RemoveFriendDialog({ friend, isRemoving, onConfirm, onClose }: Props) {
  return (
    <ConfirmDialog
      visible={friend !== null}
      title="Remover amizade?"
      description={`Você deixará de compartilhar atividades com ${friend?.name ?? 'esta pessoa'}. O histórico de vocês não será apagado.`}
      confirmLabel="Remover amizade"
      destructive
      busy={isRemoving}
      onConfirm={() => { if (friend) onConfirm(friend.id); }}
      onCancel={onClose}
    />
  );
}
