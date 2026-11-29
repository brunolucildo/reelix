import { Button } from '@/components/ui';
import { useMovieWatchedToggle } from '@/features/tracking/hooks/use-tracking';

/** The primary action of a movie: mark it as watched (or undo it). */
export function MovieWatchedAction({ titleId, title }: { titleId: string; title: string }) {
  const { status, isWatched, isBusy, toggle } = useMovieWatchedToggle(titleId);

  if (status.isError) {
    return (
      <Button
        label="Tentar carregar se você já viu"
        variant="secondary"
        onPress={() => void status.refetch()}
      />
    );
  }

  return (
    <Button
      label={isWatched ? 'Assistido' : 'Marcar como assistido'}
      icon={isWatched ? 'check' : 'eye'}
      variant={isWatched ? 'secondary' : 'primary'}
      // The name starts with the visible label (WCAG 2.5.3, spec 0024 R6) and adds the title.
      accessibilityLabel={isWatched ? `Assistido: ${title}. Toque para desmarcar` : `Marcar como assistido: ${title}`}
      loading={status.isPending || isBusy}
      disabled={status.isFetching}
      onPress={toggle}
    />
  );
}
