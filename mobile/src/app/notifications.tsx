import { useRouter } from 'expo-router';
import { RefreshControl, SectionList, StyleSheet, View } from 'react-native';

import { SectionState } from '@/components/feedback/section-state';
import { ScreenHeader } from '@/components/navigation/screen-header';
import { Button, EmptyState, Screen, SectionHeader, Switch, Text } from '@/components/ui';
import {
  groupNotificationsByDay,
  NotificationRow,
} from '@/features/notifications/components/notification-inbox';
import { useNotifications } from '@/features/notifications/hooks/use-notifications';
import { colors, spacing } from '@/theme/tokens';

export default function NotificationsScreen() {
  const router = useRouter();
  const {
    preferences, inbox, items, savePreferences, markRead, enablePush, feedback, clearFeedback,
  } = useNotifications();

  const loading = preferences.isPending || inbox.isPending;
  const failed = preferences.isError || inbox.isError;
  const retry = () => {
    void preferences.refetch();
    void inbox.refetch();
  };

  if (loading || failed) {
    return (
      <Screen gap="large">
        <ScreenHeader title="Notificações" back />
        <SectionState
          loading={loading}
          loadingLabel="Carregando notificações"
          skeleton="rows"
          error={failed ? { message: 'Não foi possível carregar as notificações.', onRetry: retry, retrying: inbox.isFetching || preferences.isFetching } : null}
        />
      </Screen>
    );
  }

  const settings = (
    <View style={styles.settings}>
      <SectionHeader title="Avisos" />
      <Switch
        label="Atividades sociais"
        description="Solicitações de amizade e confirmações."
        value={preferences.data.socialEnabled}
        disabled={savePreferences.isPending}
        onValueChange={(socialEnabled) => {
          clearFeedback();
          savePreferences.mutate({ ...preferences.data, socialEnabled });
        }}
      />
      <View style={styles.block}>
        <Text variant="body" weight="semiBold">Episódios e estreias</Text>
        <Text variant="bodySmall" tone="secondary">
          Ainda indisponível: os avisos de catálogo chegam quando a fonte de atualizações estiver pronta.
        </Text>
      </View>
      <View style={styles.block}>
        <Text variant="body" weight="semiBold">Avisos fora do app</Text>
        <Text variant="bodySmall" tone="secondary">
          Funciona no app instalado. Sem isso, os avisos continuam nesta tela.
        </Text>
        <Button
          label="Ativar notificações neste aparelho"
          loading={enablePush.isPending}
          onPress={() => {
            clearFeedback();
            enablePush.mutate();
          }}
          variant="secondary"
        />
      </View>
      {feedback ? <Text accessibilityLiveRegion="polite" variant="bodySmall" weight="semiBold" tone="success">{feedback}</Text> : null}
    </View>
  );

  return (
    <Screen scroll="none" contentStyle={styles.frame}>
      <SectionList
        sections={groupNotificationsByDay(items)}
        keyExtractor={(item) => item.id}
        renderItem={({ item }) => <NotificationRow item={item} onRead={(id) => markRead.mutate(id)} />}
        renderSectionHeader={({ section }) => (
          <Text accessibilityRole="header" variant="label" weight="semiBold" tone="secondary" style={styles.day}>
            {section.title}
          </Text>
        )}
        stickySectionHeadersEnabled={false}
        contentContainerStyle={styles.content}
        refreshControl={<RefreshControl refreshing={inbox.isRefetching && !inbox.isFetchingNextPage} onRefresh={retry} tintColor={colors.brand} />}
        onEndReached={() => { if (inbox.hasNextPage && !inbox.isFetching) void inbox.fetchNextPage(); }}
        onEndReachedThreshold={0.4}
        ListHeaderComponent={<ScreenHeader title="Notificações" back />}
        ListEmptyComponent={(
          <EmptyState
            brand
            title="Nenhum aviso por aqui"
            description="Pedidos de amizade e confirmações aparecem nesta tela."
            action={{ label: 'Ver amigos', onPress: () => router.push('/social') }}
          />
        )}
        ListFooterComponent={(
          <View style={styles.footer}>
            {inbox.hasNextPage ? (
              <Button label="Carregar mais" loading={inbox.isFetchingNextPage} onPress={() => void inbox.fetchNextPage()} variant="secondary" />
            ) : null}
            {settings}
          </View>
        )}
      />
    </Screen>
  );
}

const styles = StyleSheet.create({
  frame: { flex: 1 },
  content: { flexGrow: 1, gap: spacing.small, paddingBottom: spacing.large },
  day: { paddingTop: spacing.large },
  footer: { gap: spacing.large, paddingTop: spacing.large },
  settings: { gap: spacing.medium },
  block: { gap: spacing.small },
});
