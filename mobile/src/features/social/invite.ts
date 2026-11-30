import * as Linking from 'expo-linking';

/** The invite link holds only the account id: never an e-mail, a name or a token (spec 0029, R6). */
export function createInviteUrl(accountId: string): string {
  return Linking.createURL(`/social-profile/${accountId}`);
}

/** The text of the invite. A custom link is not always tappable in a chat app, so it says how to open it. */
export function createInviteMessage(accountId: string): string {
  return [
    'Vem para o Reelix! Abra este link no celular em que o Reelix está instalado para me adicionar como amigo:',
    createInviteUrl(accountId),
    'Se o link não abrir ao tocar, copie e cole no navegador do celular com o Reelix instalado.',
  ].join('\n\n');
}
