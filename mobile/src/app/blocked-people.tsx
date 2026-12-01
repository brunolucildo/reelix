import { useState } from 'react';
import { View } from 'react-native';

import { SectionState } from '@/components/feedback/section-state';
import { ScreenHeader } from '@/components/navigation/screen-header';
import { Button, Pagination, Screen, Text, UserAvatar } from '@/components/ui';
import { useBlockedPeople, useUnblockPerson } from '@/features/moderation/hooks/use-blocked-people';
import { formatDateMedium } from '@/lib/format';
import { spacing } from '@/theme/tokens';

/**
 * "Pessoas bloqueadas" (spec 0030, R10): who the person blocked, 20 per page (spec 0033, R2), with a
 * way to lift each block.
 */
export default function BlockedPeopleScreen() {
  const [page, setPage] = useState(1);
  const blocked = useBlockedPeople(page);
  const unblock = useUnblockPerson();
  const people = blocked.data?.items ?? [];

  // Unblocking the last person of a page that is not the first goes back one page.
  const unblockPerson = (accountId: string) => {
    const lastOnPage = people.length === 1 && page > 1;
    unblock.mutate(accountId, { onSuccess: () => { if (lastOnPage) setPage(page - 1); } });
  };

  return (
    <Screen gap="large">
      <ScreenHeader title="Pessoas bloqueadas" back />
      <Text tone="secondary">
        Você e as pessoas bloqueadas não veem o conteúdo um do outro. Ao desbloquear, a amizade não volta sozinha.
      </Text>
      <SectionState
        loading={blocked.isPending}
        loadingLabel="Carregando pessoas bloqueadas"
        skeleton="rows"
        error={blocked.isError ? {
          message: 'Não foi possível carregar as pessoas bloqueadas.',
          onRetry: () => void blocked.refetch(),
          retrying: blocked.isFetching,
        } : null}
        empty={people.length === 0 ? { brand: true, title: 'Você não bloqueou ninguém.', description: 'Para bloquear alguém, abra o perfil da pessoa.' } : null}
      >
        <View style={{ gap: spacing.medium }}>
          {people.map((person) => (
            <View key={person.accountId} style={{ flexDirection: 'row', alignItems: 'center', gap: spacing.small }}>
              <UserAvatar name={person.displayName} avatarKey={person.avatarKey} />
              <View style={{ flex: 1 }}>
                <Text variant="label">{person.displayName}</Text>
                <Text variant="caption" tone="secondary">Bloqueada em {formatDateMedium(new Date(person.blockedAt))}</Text>
              </View>
              <Button
                label={`Desbloquear ${person.displayName}`}
                variant="secondary"
                size="sm"
                loading={unblock.isPending && unblock.variables === person.accountId}
                onPress={() => unblockPerson(person.accountId)}
              />
            </View>
          ))}
        </View>
        {blocked.data ? (
          <Pagination
            page={page}
            pageSize={blocked.data.pageSize}
            totalCount={blocked.data.totalCount}
            onChange={setPage}
            isFetching={blocked.isFetching}
            label="pessoas bloqueadas"
          />
        ) : null}
      </SectionState>
    </Screen>
  );
}
