import { useRouter } from 'expo-router';
import { Pressable, StyleSheet, View } from 'react-native';

import { Text } from '@/components/ui';
import type { NotificationInboxItem } from '@/features/notifications/api/notifications-api';
import { formatDayHeading, formatTimeShort, localDateKey } from '@/lib/format';
import { borderWidths, colors, dimensions, opacities, radii, spacing } from '@/theme/tokens';

export type NotificationDay = { key: string; title: string; data: NotificationInboxItem[] };

/** Groups the inbox by local day, keeping the API order (newest first). */
export function groupNotificationsByDay(items: NotificationInboxItem[]): NotificationDay[] {
  const days: NotificationDay[] = [];
  for (const item of items) {
    const key = localDateKey(new Date(item.createdAt));
    const last = days[days.length - 1];
    if (last?.key === key) last.data.push(item);
    else days.push({ key, title: formatDayHeading(item.createdAt), data: [item] });
  }
  return days;
}

/** One inbox item: opening it marks it as read and goes to the related screen. Unread says so in text. */
export function NotificationRow({ item, onRead }: { item: NotificationInboxItem; onRead: (id: string) => void }) {
  const router = useRouter();
  const unread = !item.readAt;
  return (
    <Pressable
      accessibilityRole="link"
      accessibilityLabel={`${unread ? 'Nova. ' : ''}${item.title}. ${item.body}. ${formatTimeShort(item.createdAt)}.`}
      onPress={() => {
        if (unread) onRead(item.id);
        router.push(item.deepLink);
      }}
      style={({ pressed }) => [styles.row, pressed && styles.pressed]}
    >
      <View style={styles.marker}>{unread ? <View style={styles.dot} /> : null}</View>
      <View style={styles.copy}>
        <Text variant="body" weight={unread ? 'bold' : 'semiBold'}>{item.title}</Text>
        <Text variant="bodySmall" tone="secondary">{item.body}</Text>
        <Text variant="caption" tone="secondary" numeric>
          {unread ? `Nova, ${formatTimeShort(item.createdAt)}` : formatTimeShort(item.createdAt)}
        </Text>
      </View>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  row: {
    flexDirection: 'row',
    gap: spacing.small,
    paddingVertical: spacing.medium,
    minHeight: dimensions.minimumTouchTarget,
    borderBottomWidth: borderWidths.thin,
    borderBottomColor: colors.border,
  },
  pressed: { opacity: opacities.pressed },
  marker: { width: dimensions.dotSize, paddingTop: spacing.small },
  dot: { width: dimensions.dotSize, height: dimensions.dotSize, borderRadius: radii.pill, backgroundColor: colors.brand },
  copy: { flex: 1, gap: spacing.extraSmall },
});
