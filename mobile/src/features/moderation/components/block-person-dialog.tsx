import { ConfirmDialog } from '@/components/ui/confirm-dialog';
import { useBlockPerson } from '@/features/moderation/hooks/use-block-person';

type Props = {
  visible: boolean;
  accountId: string;
  displayName: string;
  onClose: () => void;
};

/** Confirmation before blocking a person (spec 0030, R10): the effect is mutual and the friendship ends. */
export function BlockPersonDialog({ visible, accountId, displayName, onClose }: Props) {
  const block = useBlockPerson();

  return (
    <ConfirmDialog
      visible={visible}
      title={`Bloquear ${displayName}?`}
      description={`Vocês deixarão de ver o conteúdo um do outro. A amizade, se houver, será desfeita. Você pode desbloquear em Configurações.`}
      confirmLabel="Bloquear"
      destructive
      busy={block.isPending}
      onConfirm={() => block.mutate({ accountId, displayName }, { onSuccess: onClose })}
      onCancel={onClose}
    />
  );
}
