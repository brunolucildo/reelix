import { useState } from 'react';
import { Pressable, StyleSheet, View } from 'react-native';

import { Button, Icon, Input, Text } from '@/components/ui';
import { ModalDialog } from '@/components/ui/modal-dialog';
import {
  REPORT_DETAILS_MAX_LENGTH,
  REPORT_REASONS,
  type ReportReason,
  type ReportTargetType,
} from '@/features/moderation/api/moderation-api';
import { useBlockPerson } from '@/features/moderation/hooks/use-block-person';
import { useReportContent } from '@/features/moderation/hooks/use-report-content';
import { borderWidths, colors, dimensions, radii, spacing } from '@/theme/tokens';

type Props = {
  visible: boolean;
  targetType: ReportTargetType;
  targetId: string;
  /** What is being reported, in the sentence "Denunciar <subject>" ("comentário", "perfil", "avaliação"). */
  subject: string;
  /** The author's name, when the report knows it, for "Bloquear também". */
  authorName?: string;
  /** The author's account, when the screen already has it (the API also answers it with the report). */
  authorAccountId?: string;
  onClose: () => void;
};

/**
 * "Denunciar": the reason of the report (a fixed list) and an optional text, then, once it is sent,
 * the offer to block the author too (spec 0030, R16). The reported person never learns who reported.
 */
export function ReportDialog({ visible, targetType, targetId, subject, authorName, authorAccountId, onClose }: Props) {
  const [reason, setReason] = useState<ReportReason | null>(null);
  const [details, setDetails] = useState('');
  const report = useReportContent();
  const block = useBlockPerson();
  const sent = report.isSuccess;
  const ownerAccountId = authorAccountId ?? report.data?.ownerAccountId;

  const close = () => {
    onClose();
    setReason(null);
    setDetails('');
    report.reset();
    block.reset();
  };

  const submit = () => {
    if (reason) {
      report.mutate({ targetType, targetId, reason, details });
    }
  };

  const blockToo = () => {
    if (ownerAccountId) {
      block.mutate({ accountId: ownerAccountId, displayName: authorName ?? 'esta pessoa' }, { onSuccess: close });
    }
  };

  return (
    <ModalDialog
      visible={visible}
      title={sent ? 'Denúncia enviada' : `Denunciar ${subject}`}
      busy={report.isPending || block.isPending}
      onClose={close}
    >
      {sent ? (
        <View style={styles.content}>
          <Text tone="secondary">Obrigado. A denúncia é anônima: a pessoa não vai saber quem denunciou.</Text>
          {ownerAccountId ? (
            <Button
              label={`Bloquear ${authorName ?? 'esta pessoa'} também`}
              variant="secondary"
              loading={block.isPending}
              onPress={blockToo}
            />
          ) : null}
          <Button label="Fechar" variant="quiet" disabled={block.isPending} onPress={close} />
        </View>
      ) : (
        <View style={styles.content}>
          <Text tone="secondary">Escolha o motivo. A denúncia é anônima: a pessoa não vai saber quem denunciou.</Text>
          <View accessibilityRole="radiogroup" accessibilityLabel="Motivo da denúncia" style={styles.reasons}>
            {REPORT_REASONS.map((option) => {
              const selected = reason === option.value;
              return (
                <Pressable
                  key={option.value}
                  accessibilityRole="radio"
                  accessibilityLabel={option.label}
                  accessibilityState={{ checked: selected }}
                  aria-checked={selected}
                  onPress={() => setReason(option.value)}
                  style={[styles.reason, selected ? styles.reasonSelected : null]}
                >
                  <View style={[styles.radio, selected ? styles.radioSelected : null]}>
                    {selected ? <Icon name="check" size="small" /> : null}
                  </View>
                  <Text variant="body">{option.label}</Text>
                </Pressable>
              );
            })}
          </View>
          <Input
            label="Detalhes (opcional)"
            value={details}
            onChangeText={setDetails}
            multiline
            maxLength={REPORT_DETAILS_MAX_LENGTH}
            placeholder="Conte o que aconteceu, se quiser."
          />
          <Button label="Enviar denúncia" disabled={reason === null} loading={report.isPending} onPress={submit} />
          <Button label="Cancelar" variant="quiet" disabled={report.isPending} onPress={close} />
        </View>
      )}
    </ModalDialog>
  );
}

const styles = StyleSheet.create({
  content: { gap: spacing.medium },
  reasons: { gap: spacing.small },
  reason: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: spacing.small,
    minHeight: dimensions.minimumTouchTarget,
    paddingHorizontal: spacing.medium,
    borderRadius: radii.medium,
    borderWidth: borderWidths.thin,
    borderColor: colors.border,
  },
  reasonSelected: { borderColor: colors.brand },
  radio: {
    width: dimensions.iconSize,
    height: dimensions.iconSize,
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: radii.pill,
    borderWidth: borderWidths.thin,
    borderColor: colors.border,
  },
  radioSelected: { borderColor: colors.brand },
});
