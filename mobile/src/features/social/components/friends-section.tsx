import { useRouter } from 'expo-router';
import { Pressable, Text, View } from 'react-native';

import { Button } from '@/components/ui/button';
import { EmptyState } from '@/components/ui/empty-state';
import { UserAvatar } from '@/components/ui/user-avatar';
import { socialStyles as styles } from '@/features/social/components/social-styles';
import type { useSocialQueries } from '@/features/social/hooks/use-social-queries';

type Props = {
  friends: ReturnType<typeof useSocialQueries>['friends'];
  allFriends: ReturnType<typeof useSocialQueries>['allFriends'];
  busy: boolean;
  onRemove: (relationshipId: string, displayName: string) => void;
  onFindPeople: () => void;
};

/** "Amigos": accepted friends, with a shortcut to each profile and the remove action. */
export function FriendsSection({ friends, allFriends, busy, onRemove, onFindPeople }: Props) {
  const router = useRouter();

  return (
    <View style={styles.section}>
      <Text style={styles.sectionTitle}>Seus amigos</Text>
      {allFriends.length === 0 && !friends.isPending && !friends.isError ? (
        <EmptyState
          brand
          title="Você ainda não segue ninguém"
          description="Busque pessoas pelo nome de exibição."
          action={{ label: 'Buscar pessoas', onPress: onFindPeople }}
        />
      ) : allFriends.map((friend) => (
        <View key={friend.relationshipId} style={styles.listRow}>
          <UserAvatar name={friend.displayName} avatarKey={friend.avatarKey} uri={friend.avatarUrl} />
          <Pressable
            accessibilityRole="link"
            disabled={busy}
            onPress={() => router.push({
              pathname: '/social-profile/[accountId]',
              params: { accountId: friend.accountId },
            })}
            style={styles.friendLink}
          >
            <Text style={styles.rowTitle}>{friend.displayName}</Text>
          </Pressable>
          <Pressable
            accessibilityRole="button"
            disabled={busy}
            accessibilityLabel={`Remover ${friend.displayName} dos amigos`}
            onPress={() => onRemove(friend.relationshipId, friend.displayName)}
            style={styles.actionButton}
          >
            <Text style={styles.actionText}>Remover</Text>
          </Pressable>
        </View>
      ))}
      {friends.hasNextPage ? (
        <Button label="Mais amigos" loading={friends.isFetchingNextPage} onPress={() => void friends.fetchNextPage()} variant="secondary" />
      ) : null}
    </View>
  );
}
