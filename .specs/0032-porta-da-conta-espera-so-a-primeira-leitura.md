# 0032 — Porta da conta espera só a primeira leitura

- Status: concluída
- Origem: segundo teste no aparelho (2026-11-30)

## Problema
Com a API inacessível, a primeira leitura de `/auth/me` falha. Ao abrir a aba Amigos, outra tela monta `useAccount`, a consulta sem dados volta a `pending` e a raiz do app trocava o navegador por "Carregando sua conta". Ao voltar, o navegador era remontado e o usuário caía em "Página não encontrada".

## Requisitos
- R1: a raiz espera a primeira leitura da conta uma única vez por sessão (sucesso ou falha).
- R2: refetch posterior (de qualquer tela) não desmonta o navegador.
- R3: sair da conta reinicia a espera para a próxima entrada.

## Acceptance Criteria
- Hook `useAccountGate` com 4 testes: primeira leitura e abertura; sem espera deslogado; abre após falha; não fecha de novo com refetch de outro observador.

## Fora de escopo
Conectividade com a API no aparelho (checklist de `OPERATIONS.md`).
