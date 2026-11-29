# 0026 — Marca alinhada ao modelo: símbolo, cores e tipografia

> Spec executável. Preencha todas as seções; `TODO` é lacuna, não requisito.
> Use `create-spec` para criar, `refine-spec` para auditar e `implement-me` para executar.

- **Status:** concluída (2026-11-29)
- **Slug:** marca-alinhada-ao-modelo
- **Data:** 2026-11-29
- **Atualizado em:** 2026-11-29
- **Owner:** Usuário
- **Relacionados:** `.docs/design/visual_identity.png` (modelo); prévia `.docs/design/brand-proposta-0026.png`; `mobile/assets/brand/` e `scripts/generate-brand-assets.mjs`; `src/theme/tokens.ts`; ADR 0016 (tokens e primitivos); specs `0019` e `0020`

## 1. Escopo

### Dentro do escopo

- **Símbolo:** redesenhar o R como no modelo: fita de largura constante (haste com 3 furos de filme arredondados, faixa superior, diagonal e perna), triângulo de play como espaço negativo, perna dobrando por cima da diagonal, gradiente `#FF3B30` → `#B91C1C` com sombra na dobra. Versões: cor (gradiente), uma cor (branco, preto) e máscara monocromática.
- **Peças geradas:** `symbol`, logos horizontal, vertical, branco e preto, ícones do app (escuro, claro com R branco sobre vermelho, adaptativo do Android, monocromático), favicon e splash, todos por `npm run brand:generate`.
- **Paleta do modelo nos tokens:** `brand` `#FF3B30`, tom profundo `#B91C1C`, `brandSurface` `#3B0F10`, `background` `#0F0F10`, `surfaceElevated`/`border` com `#2A2A2E`, `neutral` `#E5E7EB`; `brandSecondary` e `error` recalculados para manter distinção e contraste. Pares validados por `npm run tokens:check`.
- **Tipografia:** trocar Sora por Plus Jakarta Sans (`@expo-google-fonts/plus-jakarta-sans`, mesmos pesos 400 a 800) no app e no wordmark.
- Recapturar as 21 telas, atualizar `DESIGN.md`, `DESIGN_SYSTEM.md`, `mobile/assets/brand/README.md` e `brand-preview.html`.

### Fora do escopo

- Ilustrações, avatares, badges e ícones de navegação/gênero além da troca de cor (desenho igual).
- Mudar layout, copy ou navegação das telas.
- Tema claro do app.
- Publicar ícones nas lojas (só os arquivos; build EAS fica para quando houver release).

## 2. Contexto

O kit da `0019` seguiu o modelo de longe: o R ficou com formas grossas e um bojo cheio, a cor virou rosa (`#FF2D55`) e a fonte, Sora. O usuário avaliou que o logo não ficou parecido com o modelo e escolheu alinhar símbolo, cores e fonte (2026-11-29). A prévia `.docs/design/brand-proposta-0026.png` mostra o novo R lado a lado com o modelo e com o atual.

## 3. Necessidade de negócio

| Item                     | Descrição |
| ------------------------ | --------- |
| Usuário/papel afetado    | Todo usuário (ícone, entrada, cores de ação em todas as telas) |
| Decisão ou ação que muda | A marca do app passa a ser reconhecida como a do modelo aprovado |
| Resultado esperado       | Símbolo, cores e tipografia do modelo, sem perder contraste nem alvos de toque |
| Métrica de sucesso       | Usuário aprova a prévia; `tokens:check` com todos os pares no alvo; capturas das 21 telas atualizadas |

## 4. Requisitos

| ID  | Requisito | Prioridade | Critério de aceite |
| --- | --------- | ---------- | ------------------ |
| R1  | Novo símbolo aprovado pelo usuário antes de ser aplicado | Must | Given a prévia, When o usuário aprova, Then o desenho entra no gerador; ajustes pedidos voltam para a prévia |
| R2  | Gerador produz todas as peças a partir de um só desenho, em SVG sem raster e PNG nos tamanhos atuais | Must | `npm run brand:generate` regenera `logos/`, `app-icons/` e favicon; nenhum SVG embute imagem |
| R3  | Versões de uma cor legíveis (sem depender do gradiente) e máscara monocromática do Android sem sobreposição visível | Must | Given o ícone monocromático e o logo branco/preto, Then a silhueta é a mesma da versão em cor |
| R4  | Paleta do modelo nos tokens com contraste: texto sobre `brand` com `onBrand` (5,40:1 com `#0F0F10`); `brand` sobre `background` ≥ 3:1 (5,40:1); foco e links (`brandSecondary`) ≥ 4,5:1 sobre `background` e `brandSurface`; `error` distinto de `brand` | Must | `npm run tokens:check` passa com os novos pares; texto branco sobre `brand` (3,55:1) proibido como hoje |
| R5  | Plus Jakarta Sans em todo o app (pesos 400 a 800) e no wordmark | Must | Fontes carregadas no `_layout`; `fontFamily` aponta para Plus Jakarta Sans; nenhuma referência a Sora fora do histórico |
| R6  | Ícones do app e splash no `app.json` usam as peças novas | Must | `app.json` aponta para os PNGs gerados; `npx expo-doctor` sem falha nova |
| R7  | Telas sem regressão visual além da cor e da fonte: sem texto cortado, alvos ≥ 44 px | Must | `design:audit` passa; capturas das 21 telas revisadas; E2E verde |
| R8  | Documentação da marca | Must | `DESIGN.md` (paleta, tipografia), `DESIGN_SYSTEM.md`, `assets/brand/README.md` e `brand-preview.html` atualizados |

## 5. Fluxos e estados

Não se aplica a fluxo de dados: a mudança é visual. Todos os estados das telas (vazio, carregando, erro) são recapturados com a paleta e a fonte novas.

## 6. Acceptance Criteria

- [x] Given a prévia, Then o usuário aprovou o símbolo (registro na §12).
- [ ] Given `npm run brand:generate`, Then todas as peças são regeneradas do novo desenho.
- [ ] Given `npm run tokens:check`, `npm run lint`, `npx tsc --noEmit`, `npm run test:coverage`, `npm run design:audit` e `npm run test:e2e`, Then passam.
- [ ] Given as 21 telas recapturadas, Then nenhuma tem texto cortado ou alvo menor que 44 px.

## 7. O que fazer

1. Aprovação da prévia (R1).
2. Portar o desenho para `generate-brand-assets.mjs` (gradiente na versão em cor, silhueta única nas de uma cor) e regenerar.
3. Tokens: paleta, `tokens:sync`, `tokens:check`; ajustar `brandSecondary`/`error` se algum par falhar.
4. Fonte: `npx expo install @expo-google-fonts/plus-jakarta-sans`, `fontFamily` e carregamento no `_layout`; Jest e E2E.
5. Recapturar telas, revisar, atualizar docs; ADR (troca de tipografia e paleta da marca).

## 8. O que não fazer

- Não aplicar o símbolo sem aprovação; não usar raster dentro de SVG.
- Não baixar contraste para "ficar igual ao modelo": se um par falhar, ajustar o tom e registrar.
- Não mudar layout ou copy junto.

## 9. Riscos e dependências

| Tipo        | Descrição | Mitigação |
| ----------- | --------- | --------- |
| Dependência | `@expo-google-fonts/plus-jakarta-sans` (0.4.2, mesmo pacote-família da Sora, licença OFL) | Instalar com `npx expo install` |
| Risco       | Plus Jakarta Sans tem métricas diferentes da Sora: textos podem quebrar ou cortar | Recaptura das 21 telas a 375 e 768 px; E2E |
| Risco       | Vermelho-laranja próximo do coral de erro (`#FF7A59`) | Recalcular `error` para manter ≥ 25° de matiz de distância ou outro sinal; erro sempre com texto |
| Risco       | Gradiente some em tamanhos pequenos (favicon, ícone de notificação) | Versão de uma cor abaixo de 48 px |

## 10. Resultado

- **Comando/verificação:** `npm run brand:generate`, `npm run tokens:check`, gates do mobile, `npm run design:audit`, `npm run test:e2e`.
- **Evidência esperada:** prévia aprovada; peças regeneradas; capturas novas; gates verdes.
- **Comportamento observável:** ícone, entrada e ações do app com o R, o vermelho e a fonte do modelo.

## 11. Perguntas abertas e premissas

| Pergunta/Premissa | Impacto | Bloqueante? | Quem decide |
| ----------------- | ------- | ----------- | ----------- |
| ~~O símbolo da prévia está aprovado?~~ **Aprovado pelo usuário em 2026-11-29** | R1 | — | Usuário |
| Premissa: tagline continua em inglês ("YOUR STORIES. YOUR SCREEN."), como no modelo | Logo | Não | Usuário |
| Premissa: ícone escuro é o principal (lojas e iOS); o claro fica como alternativo | Ícones | Não | Usuário |

## 12. Refinamento

| Data       | O que mudou | Motivo |
| ---------- | ----------- | ------ |
| 2026-11-29 | Criação, com prévia do novo símbolo | Usuário não aprovou o logo atual; escolheu símbolo + cores + fonte e o redesenho em SVG |
| 2026-11-29 | Prévia aprovada e spec implementada: símbolo, paleta e fonte aplicados; `error` passou de coral a rosa (`#FF7AA8`) porque o coral ficou a 12° do novo vermelho; `expo install` bloqueado pelo proxy, fonte instalada com `npm`; ADR 0023 | Plano `.plans/0026-marca-alinhada-ao-modelo-plan.md` |
