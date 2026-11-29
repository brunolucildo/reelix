import { SegmentedControl } from '@/components/ui/segmented-control';

export type HomeContentType = 'movie' | 'series';

type Props = {
  selected: HomeContentType;
  onSelect: (type: HomeContentType) => void;
};

/** Séries / Filmes switch at the top of the Home. */
export function HomeContentTabs({ selected, onSelect }: Props) {
  return (
    <SegmentedControl
      accessibilityLabel="Tipo de conteúdo"
      options={[
        { value: 'series', label: 'Séries' },
        { value: 'movie', label: 'Filmes' },
      ]}
      value={selected}
      onChange={onSelect}
    />
  );
}
