# 0031 — Correções do primeiro teste no aparelho: ícone adaptativo e carregamento da conta

- **Status:** concluída (2026-11-30)
- **Slug:** correcoes-do-primeiro-teste-no-aparelho
- **Data:** 2026-11-30
- **Owner:** Usuário
- **Relacionados:** spec `0026` (marca e ícones), spec `0027` (portão da conta na raiz do app), ADR 0023

## 1. Escopo

Dentro: o R do ícone adaptativo do Android deve caber na área segura da máscara; o app não pode ficar minutos em "Carregando sua conta" quando a API não responde.
Fora: mudar o desenho do R, o ícone do iOS e do web, a tela de erro da Home.

## 2. Contexto

No primeiro teste no Samsung (APK de development), o usuário viu (1) o R do ícone ocupando o ícone todo e encostando nas bordas da máscara e (2) "Carregando sua conta" por mais de 2 minutos. A causa de (2) foi uma API inalcançável (`EXPO_PUBLIC_API_URL` com `localhost`): sem tempo limite no `fetch`, o Android espera a conexão por minutos, e o portão da raiz só abre depois da leitura de `/auth/me`, que ainda tentava de novo uma vez.

## 3. Requisitos

| ID | Requisito | Prioridade | Critério de aceite |
| -- | --------- | ---------- | ------------------ |
| R1 | O R do ícone adaptativo (cor e monocromático) cabe na área segura de 66 dp da máscara circular | Must | Given o PNG de 432 px, Then o símbolo ocupa 190 px (44%) centrado; conferido simulando as máscaras circular e arredondada |
| R2 | Toda requisição à API tem tempo limite (padrão 20 s); estourar é falha de rede, cancelar pelo chamador continua sendo cancelamento | Must | Jest com relógio falso: 19,99 s ainda pendente, 20 s `ApiNetworkError`; `timeoutMs` do chamador respeitado; abort do chamador não vira `ApiNetworkError` |
| R3 | A leitura da conta que o portão da raiz espera dá o prazo de 8 s e não tenta de novo, então o app abre e cada tela mostra o próprio erro | Must | Jest: falha de rede deixa `isPending` falso com 1 chamada; conexão muda falha em 8 s |

## 4. O que não fazer

Não esconder o portão da conta (conta com exclusão agendada continua vendo só a tela de exclusão quando a leitura funciona); não baixar o tempo limite global abaixo do que o catálogo leva em dia ruim.

## 5. Riscos

O ícone só muda em um APK novo (`eas build`). Uma API lenta (> 20 s) agora falha em vez de esperar; o app mostra o erro com "Tentar novamente".

## 6. Refinamento

| Data | O que mudou | Motivo |
| ---- | ----------- | ------ |
| 2026-11-30 | Criação e implementação: `generate-brand-assets.mjs` (escala 1,9), `httpRequest` com `timeoutMs`, `useAccount` sem retry e com 8 s; Jest 216 | Relato do usuário no teste do Samsung |
