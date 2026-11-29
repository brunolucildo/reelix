import { useState } from 'react';
import { ActivityIndicator, ScrollView, StyleSheet, Text, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { Button } from '@/components/ui/button';
import { Pagination } from '@/components/ui/pagination';
import { BackButton } from '@/components/navigation/back-button';
import { OwnRatingCard } from '@/features/ratings/components/own-rating-card';
import { useOwnRatings } from '@/features/ratings/hooks/use-own-ratings';
import { colors, fontFamily, spacing, typography } from '@/theme/tokens';

export default function MyRatingsScreen() {
  const [page, setPage] = useState(1);
  const ratings = useOwnRatings(page);
  return (
    <SafeAreaView style={styles.screen}>
      <ScrollView contentContainerStyle={styles.content}>
        <BackButton />
        <Text accessibilityRole="header" style={styles.title}>Minhas avaliações</Text>
        {ratings.isPending ? <ActivityIndicator color={colors.brand} /> : null}
        {ratings.isError ? <Button label="Tentar novamente" onPress={() => void ratings.refetch()} /> : null}
        {ratings.data?.totalCount === 0 ? <Text style={styles.body}>Você ainda não avaliou títulos.</Text> : null}
        <View style={styles.cards}>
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
      </ScrollView>
    </SafeAreaView>
  );
}

const styles = StyleSheet.create({
  screen: { flex: 1, backgroundColor: colors.background },
  content: { padding: spacing.medium, gap: spacing.large },
  title: { fontFamily: fontFamily.bold, fontSize: typography.title, color: colors.textPrimary },
  body: { fontFamily: fontFamily.regular, fontSize: typography.caption, color: colors.textSecondary },
  cards: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.medium },
});