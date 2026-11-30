import { useState } from 'react';
import { StyleSheet, View } from 'react-native';

import { SectionState } from '@/components/feedback/section-state';
import { Button, ConfirmDialog, SectionHeader } from '@/components/ui';
import type { CommentItem, ReviewTargetType } from '@/features/ratings/api/ratings-api';
import { CommentCard } from '@/features/ratings/components/comment-card';
import { CommentForm } from '@/features/ratings/components/comment-form';
import { ReportDialog } from '@/features/moderation/components/report-dialog';
import { RatingCard } from '@/features/ratings/components/rating-card';
import { useReviewComments } from '@/features/ratings/hooks/use-review-comments';
import { spacing } from '@/theme/tokens';

type Props = {
  targetId: string;
  targetType: ReviewTargetType;
  seriesId?: string;
  allowRating?: boolean;
};

/** Rating card, comment form and comment list of a movie, series or episode. */
export function RatingReviewSection({ targetId, targetType, seriesId, allowRating = true }: Props) {
  const target = { targetType, targetId, seriesId };
  const { comments, items, revealed, save, remove, reveal } = useReviewComments(target);
  const [editing, setEditing] = useState<{ comment: CommentItem; content: string } | null>(null);
  const [commentToDelete, setCommentToDelete] = useState<CommentItem | null>(null);
  const [commentToReport, setCommentToReport] = useState<CommentItem | null>(null);

  const beginEditing = (comment: CommentItem) => {
    const content = comment.content ?? revealed[comment.id];
    if (content === undefined) {
      return;
    }

    setEditing({ comment, content });
  };

  return (
    <View style={styles.section}>
      <SectionHeader title="Notas e comentários" />

      {allowRating ? <RatingCard target={target} /> : null}

      <CommentForm
        key={editing?.comment.id ?? 'new'}
        editing={editing ? {
          id: editing.comment.id,
          values: {
            content: editing.content,
            containsSpoiler: editing.comment.containsSpoiler,
            audience: editing.comment.audience,
          },
        } : null}
        isSaving={save.isPending}
        onSave={(commentId, values, onSuccess) => save.mutate({ commentId, values }, { onSuccess })}
        onFinish={() => setEditing(null)}
      />

      <SectionHeader title="Comentários" />
      <SectionState
        loading={comments.isPending}
        skeleton="rows"
        loadingLabel="Carregando comentários"
        error={comments.isError ? {
          message: 'Não deu para carregar os comentários. Tente de novo.',
          onRetry: () => void comments.refetch(),
          retrying: comments.isRefetching,
        } : null}
        empty={items.length === 0 ? { title: 'Nenhum comentário ainda', description: 'Conte o que achou: o primeiro comentário aparece aqui.' } : null}
      >
        <View style={styles.comments}>
          {items.map((comment) => (
            <CommentCard
              key={comment.id}
              comment={comment}
              revealedContent={revealed[comment.id]}
              isRevealing={reveal.isPending && reveal.variables === comment.id}
              isDeleting={remove.isPending && remove.variables === comment.id}
              onReveal={() => reveal.mutate(comment.id)}
              onEdit={() => beginEditing(comment)}
              onDelete={() => setCommentToDelete(comment)}
              onReport={() => setCommentToReport(comment)}
            />
          ))}
          {comments.hasNextPage ? (
            <Button
              label="Carregar mais comentários"
              variant="secondary"
              loading={comments.isFetchingNextPage}
              onPress={() => void comments.fetchNextPage()}
            />
          ) : null}
        </View>
      </SectionState>
      <ReportDialog
        visible={commentToReport !== null}
        targetType="comment"
        targetId={commentToReport?.id ?? ''}
        subject="comentário"
        authorName={commentToReport?.authorName}
        onClose={() => setCommentToReport(null)}
      />
      <ConfirmDialog
        visible={commentToDelete !== null}
        title="Excluir comentário?"
        description="O comentário sai da página deste título. Não dá para desfazer."
        confirmLabel="Excluir comentário"
        destructive
        onCancel={() => setCommentToDelete(null)}
        onConfirm={() => {
          if (commentToDelete) remove.mutate(commentToDelete.id);
          setCommentToDelete(null);
        }}
      />
    </View>
  );
}

const styles = StyleSheet.create({
  section: { gap: spacing.medium },
  comments: { gap: spacing.medium },
});
