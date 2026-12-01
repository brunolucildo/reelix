import { screen } from '@testing-library/react-native';

import { FriendsSection } from '@/features/social/components/friends-section';
import { useSocialQueries } from '@/features/social/hooks/use-social-queries';
import { onRequest } from '@/test-utils/fake-fetch';
import { renderWithProviders } from '@/test-utils/render';

const SINCE = '2030-06-15T10:00:00+00:00';

function Harness() {
  const { friends, allFriends } = useSocialQueries('friends', 'incoming', '');
  return <FriendsSection friends={friends} allFriends={allFriends} busy={false} onRemove={() => undefined} onFindPeople={() => undefined} />;
}

describe('Seus amigos (spec 0033, R4)', () => {
  it('shows the avatar each friend chose and the initials of who has none', async () => {
    onRequest('GET', '/api/v1/social/friend-requests?direction=incoming', { body: { items: [], nextCursor: null } });
    onRequest('GET', '/api/v1/social/feed', { body: { items: [], nextCursor: null } });
    onRequest('GET', '/api/v1/social/friends', {
      body: {
        items: [
          { relationshipId: '00000000-0000-4000-8000-000000000001', accountId: '00000000-0000-4000-8000-0000000000a1', displayName: 'Ana', since: SINCE, avatarKey: 'robot' },
          { relationshipId: '00000000-0000-4000-8000-000000000002', accountId: '00000000-0000-4000-8000-0000000000b2', displayName: 'Bruno', since: SINCE, avatarKey: null },
        ],
        nextCursor: null,
      },
    });
    await renderWithProviders(<Harness />);

    expect(await screen.findByLabelText('Avatar de Ana, Robô Pixel')).toBeOnTheScreen();
    expect(screen.getByLabelText('Avatar de Bruno')).toBeOnTheScreen();
    expect(screen.queryByText('A')).not.toBeOnTheScreen();
  });
});
