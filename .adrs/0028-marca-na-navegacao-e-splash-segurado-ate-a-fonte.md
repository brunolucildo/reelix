# 0028 — Marca na navegação e splash segurado até a fonte

- **Status:** aceito
- **Data:** 2026-12-01

## Contexto

Depois da entrada, o nome e o logo do Reelix não apareciam (spec `0033`). Havia três causas:

- O cabeçalho das abas tinha só o título. A `0020` (ADR 0019) proíbe pôr qualquer coisa acima dele.
- Os carregamentos de tela cheia eram um spinner.
- O Expo Router esconde o splash nativo no primeiro quadro (`maybeHideSplashScreen` no `ExpoRoot`), a menos que o app chame `preventAutoHideAsync`. Assim, o logo do splash sumia e dava lugar a um spinner genérico enquanto a fonte carregava.

## Decisão

1. A marca entra por um primitivo, o `BrandMark` (`symbol`, `symbolSmall`, `vertical`, `white`), decorativo por padrão.
2. Nas abas, o símbolo fica **ao lado** do título, nunca acima, e o título continua sendo o único `header`.
3. O `_layout` segura o splash (`SplashScreen.preventAutoHideAsync()` no escopo do módulo) e o esconde (`SplashScreen.hide()`) quando a fonte resolve, com sucesso ou com erro. Assim que o splash sai, aparece o `LoadingState fullscreen`, que desenha o mesmo `logo-vertical` no tamanho do splash (`splashLogoWidth` 220).
4. Abaixo de 48 px, o símbolo usa a peça nova `symbol-red`, de uma cor, como manda a regra da `0026`. As peças isoladas (`symbol` e `symbol-red`) usam um `viewBox` de 104 centrado no desenho, porque as pontas arredondadas passavam da caixa de 100 e eram cortadas.

## Alternativas consideradas

| Alternativa | Prós | Contras | Por que não |
| ----------- | ---- | ------- | ----------- |
| Logo horizontal só no topo da Início | Padrão de apps de streaming | Fere a regra "nada acima do título" e deixa as outras abas sem marca | O usuário escolheu o símbolo em todas as abas |
| Splash segurado até a sessão também carregar | Uma espera só, sem troca de tela | Sem texto de progresso e um caminho de falha a mais (sessão travada prenderia o splash) | O carregamento com o mesmo logo já dá continuidade e mostra o que está acontecendo |
| Símbolo em gradiente no cabeçalho | Uma peça só | Perde o detalhe abaixo de 48 px (regra da `0026`) | — |
| Corrigir o corte mudando o `markFit` de todas as peças | Uma regra só | Muda o tamanho e a posição do R nos logos e ícones já aprovados | Só as peças isoladas tinham o problema |

## Consequências

- **Positivas:**
  - A abertura do app vira uma peça só, do splash ao carregamento.
  - A marca aparece em todas as abas, sem mudar o que o leitor de tela anuncia.
  - Os vazios de tela ganham o símbolo.
  - O corte do `symbol.png` da `0026` foi corrigido.
- **Negativas:**
  - Um erro que impeça o `_layout` de renderizar prenderia o splash. O Expo Router esconde o splash em erro global não tratado, e o caminho de falha da fonte foi testado.
  - O `fade` do `setOptions` só vale no iOS.
- **Impacto:**
  - `ui/empty-state.svg` sai de uso.
  - `EmptyState` troca `illustration` por `brand`; `SectionState` aceita `empty.brand`; `ScreenHeader` ganha `brand`.
  - Os tokens `illustrationWidth` e `illustrationHeight` saem.
  - A abertura a frio no aparelho ainda precisa de verificação manual (o E2E roda só no web, que não tem splash).
