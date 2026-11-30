# 0026 — Links externos por lista de destinos permitidos e release Android por APK interno

- **Status:** aceito
- **Data:** 2026-11-30
- **Origem:** spec `0029` (`.specs/0029-app-pronto-para-release-android.md`), plano `.plans/0029-app-pronto-para-release-android-plan.md` e REELIX-005; usa a página não encontrada (spec `0025`), a conta desativada (`0027`) e o ambiente de produção (ADR 0025)

## Contexto

O app já definia o esquema `reelix://` e um callback de e-mail, mas qualquer rota podia ser aberta por um link, o toque numa notificação só conhecia `/social` e `/notifications`, e não havia perfil de build de release. O usuário decidiu em 2026-11-30: só Android, só esquema `reelix://` (sem App Links HTTPS por ora), APK interno pelo EAS e destinos título, perfil, `/social`, `/notifications` e convite de amizade.

## Decisão

1. **Uma lista de destinos permitidos** (`mobile/src/lib/deep-links.ts`): título (`provider` ∈ `tmdb`/`omdb`, `contentType` ∈ `movie`/`series`, `externalId` alfanumérico), perfil (`accountId` GUID), `/social`, `/notifications` e o callback de autenticação. Qualquer outro link, ou com parâmetro malformado (incluindo `..` e `%2F`), vai para uma rota que não existe e abre `+not-found`. A mesma função resolve links externos, o toque em notificação e o destino pendente.
2. **Entrada pelo `+native-intent`** do expo-router (`redirectSystemPath`): valida e reescreve o link antes de qualquer tela; o lançador do dev client e o link vazio abrem a raiz. Na web não há `+native-intent`: os mesmos parâmetros são validados pelas próprias telas (título inválido mostra o aviso, perfil inexistente mostra "Perfil indisponível").
3. **Destino pendente só em memória** (`usePendingDestination`): um link recebido sem sessão guarda o destino em um `useRef`, abre-o após o login e o descarta no logout, após o uso e quando a conta tem exclusão agendada (`0027`). Nada é gravado no aparelho; se o app fechar antes do login, o destino se perde (decisão do usuário).
4. **Perfil por link respeita a privacidade existente.** O endpoint `GET /social/friends/{id}/profile` já responde 404 igual para perfil invisível, conta desativada e inexistente; a tela passa a tratar 404 como "Perfil indisponível" (mensagem única, sem tentar de novo, sem toast) e erro de rede com retry. O próprio id abre a aba Perfil.
5. **Convite = link do próprio perfil.** "Convidar amigos" (aba Amigos) compartilha `reelix://social-profile/<meu id>` com a instrução "copie e cole no navegador do celular com o Reelix instalado" (esquemas personalizados nem sempre são clicáveis em apps de mensagem). Sem endpoint novo; quem tem perfil privado e não descobrível é avisado antes. O link só tem o id da conta.
6. **Callback de e-mail:** mantém o fluxo PKCE e a copy existente; passa a tratar `error_code` e oferece "Pedir novo link" por fluxo (recuperação → `/forgot-password`, cadastro → `/sign-up`). Os templates de e-mail do Supabase de produção ficam nos padrões (`{{ .ConfirmationURL }}`), sem `token_hash` direto, para que um `code` interceptado por outro app que registre `reelix://` não valha sem o verificador do aparelho.
7. **Release:** perfil `production-apk` no `eas.json` (estende `production`, APK, distribuição interna, `environment: production`, `autoIncrement` com `appVersionSource: "remote"`); variáveis `EXPO_PUBLIC_*` de produção ficam no ambiente `production` do EAS, nunca no repositório. O plugin de tráfego em claro só vale com `APP_VARIANT=development` (agora com teste).

## Alternativas consideradas

| Alternativa | Prós | Contras | Por que não |
| ----------- | ---- | ------- | ----------- |
| Deixar o expo-router resolver qualquer rota | Zero código | Qualquer tela abre por link; parâmetros inválidos chegam à tela | Superfície de entrada aberta |
| Android App Links HTTPS | Links clicáveis em qualquer app, verificados | Exige domínio e arquivo de verificação | Sem domínio ainda; evolução futura |
| Guardar o destino pendente em SecureStore | Sobrevive ao app fechado | Dado a mais no aparelho, mais testes | O usuário escolheu só memória |
| Endpoint de convite com código | Convite sem depender da visibilidade | Backend novo, regras novas de privacidade | Fora do escopo; reaproveita as regras atuais |
| AAB e Google Play agora | Caminho do lançamento | Exige conta e ficha da loja | O usuário escolheu APK interno |

## Consequências

- Todo destino novo exige uma linha na lista de `deep-links.ts` e um caso no teste; sem isso, abre a página não encontrada.
- O Android não verifica esquemas personalizados: o PKCE é a barreira contra interceptação do callback.
- O backend ainda só emite `/social` e `/notifications` nas notificações; o cliente já abre título e perfil quando houver (R9, `UserNotification`, fica para quando existir um evento que os gere).
