import { StyleSheet, View } from 'react-native';

import { Button, Icon, Text, UserAvatar } from '@/components/ui';
import type { CommentItem } from '@/features/ratings/api/ratings-api';
import { reviewsStyles as shared } from '@/features/ratings/components/reviews-styles';
import { formatDateMedium } from '@/lib/format';
import { spacing } from '@/theme/tokens';

type Props = {
  comment: CommentItem;
  revealedContent?: string;
  isRevealing: boolean;
  isDeleting: boolean;
  onReveal: () => void;
  onEdit: () => void;
  onDelete: () => void;
  /** Opens the report sheet; offered only on the comments of other people (spec 0030). */
  onReport?: () => void;
};

/** One comment: author, audience and date; spoilers stay hidden until "Mostrar spoiler". */
export function CommentCard({ comment, revealedContent, isRevealing, isDeleting, onReveal, onEdit, onDelete, onReport }: Props) {
  const visibleContent = revealedContent ?? comment.content;
  const hidden = visibleContent === null || visibleContent === undefined;
  const canReveal = comment.moderationStatus === 'published' && (comment.containsSpoiler || comment.possibleSpoiler);
  const audience = comment.audience === 'private' ? 'Só você vê' : 'Público';

  return (
    <View style={shared.card}>
      <View style={styles.meta}>
        <UserAvatar name={comment.authorName} avatarKey={comment.authorAvatarKey} />
        <View style={styles.author}>
          <Text variant="label">{comment.authorName}</Text>
          <View style={styles.details}>
            <Icon name={comment.audience === 'private' ? 'lock' : 'globe'} size="small" />
            <Text variant="caption" tone="secondary">
              {audience}, {formatDateMedium(new Date(comment.createdAt))}
            </Text>
          </View>
        </View>
      </View>
      {comment.moderationStatus === 'pending' ? (
        <Text variant="caption" tone="secondary">Em análise de spoiler. Só você vê até a análise terminar.</Text>
      ) : comment.moderationStatus === 'blocked' ? (
        <Text variant="caption" tone="error">Este comentário não foi publicado.</Text>
      ) : null}
      {!hidden ? (
        <Text variant="body">{visibleContent}</Text>
      ) : canReveal ? (
        <View style={styles.spoiler}>
          <Text variant="bodySmall" tone="secondary">
            {comment.containsSpoiler ? 'O autor marcou que este comentário tem spoiler.' : 'Este comentário pode ter spoiler.'}
          </Text>
          <Button label="Mostrar spoiler" variant="secondary" size="sm" icon="eye" loading={isRevealing} onPress={onReveal} />
        </View>
      ) : (
        <Text variant="bodySmall" tone="secondary">O texto deste comentário não está disponível.</Text>
      )}
      {comment.isOwn ? (
        <View style={styles.actions}>
          {comment.moderationStatus !== 'blocked' ? (
            <Button label="Editar comentário" variant="quiet" size="sm" disabled={hidden} onPress={onEdit} />
          ) : null}
          <Button label="Excluir comentário" variant="quiet" size="sm" loading={isDeleting} onPress={onDelete} />
        </View>
      ) : onReport && comment.moderationStatus === 'published' ? (
        <View style={styles.actions}>
          <Button label="Denunciar comentário" variant="quiet" size="sm" onPress={onReport} />
        </View>
      ) : null}
    </View>
  );
}

const styles = StyleSheet.create({
  meta: { flexDirection: 'row', alignItems: 'center', gap: spacing.small },
  author: { flex: 1, gap: spacing.extraSmall / 2 },
  details: { flexDirection: 'row', alignItems: 'center', gap: spacing.extraSmall },
  spoiler: { gap: spacing.small, alignItems: 'flex-start' },
  actions: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.small },
});
