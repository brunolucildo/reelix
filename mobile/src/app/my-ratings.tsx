import { useRouter } from 'expo-router';
import { useState } from 'react';
import { View } from 'react-native';

import { SectionState } from '@/components/feedback/section-state';
import { ScreenHeader } from '@/components/navigation/screen-header';
import { Pagination, Screen } from '@/components/ui';
import { OwnRatingCard } from '@/features/ratings/components/own-rating-card';
import { useOwnRatings } from '@/features/ratings/hooks/use-own-ratings';

export default function MyRatingsScreen() {
  const router = useRouter();
  const [page, setPage] = useState(1);
  const ratings = useOwnRatings(page);
  return (
    <Screen gap="large">
      <ScreenHeader title="Minhas avaliações" back />
      <SectionState
        loading={ratings.isPending}
        loadingLabel="Carregando suas avaliações"
        skeleton="rows"
        error={ratings.isError ? { message: 'Não foi possível carregar suas avaliações.', onRetry: () => void ratings.refetch(), retrying: ratings.isFetching } : null}
        empty={ratings.data?.totalCount === 0 ? {
          brand: true,
          title: 'Você ainda não avaliou títulos',
          description: 'Dê uma nota na página de um filme ou série e ela aparece aqui.',
          action: { label: 'Buscar títulos', onPress: () => router.push('/search') },
        } : null}
      >
        <View>
          {ratings.data?.items.map((rating) => <OwnRatingCard key={rating.id} rating={rating} />)}
        </View>
        {ratings.data ? (
          <Pagination
            label="avaliações"
            page={page}
            pageSize={ratings.data.pageSize}
            totalCount={ratings.data.totalCount}
            isFetching={ratings.isFetching}
            onChange={setPage}
          />
        ) : null}
      </SectionState>
    </Screen>
  );
}
