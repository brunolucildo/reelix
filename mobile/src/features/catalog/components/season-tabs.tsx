import { SegmentedControl } from '@/components/ui/segmented-control';
import type { CatalogSeasonSummary } from '@/features/catalog/api/catalog-api';

type Props = {
  seasons: CatalogSeasonSummary[];
  selected: number | null;
  onSelect: (seasonNumber: number) => void;
};

export function SeasonTabs({ seasons, selected, onSelect }: Props) {
  return (
    <SegmentedControl
      scrollable
      accessibilityLabel="Temporadas"
      options={seasons.map((season) => ({
        value: season.seasonNumber,
        label: season.seasonNumber === 0 ? 'Especiais' : `Temporada ${season.seasonNumber}`,
      }))}
      value={selected ?? -1}
      onChange={onSelect}
    />
  );
}
