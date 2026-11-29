/**
 * Named exceptions to the accessibility check (spec 0023, R10): each one says which axe rule, on
 * which screen, why, and who removes it. They were measured on 2026-11-29 and are app defects on
 * React Native Web; spec 0023 does not change the app, so they wait for the follow-up spec of
 * web accessibility fixes (QA.md, debt 20). A new violation, or one on another screen, fails.
 */
export type AxeException = { rule: string; screen: string; reason: string; owner: string };

const OWNER = 'spec de correções de acessibilidade no web (a criar; QA.md, dívida 20)';
const ALL_SCREENS = [
  'inicio', 'busca', 'detalhe', 'acompanhamento', 'minha-lista',
  'perfil', 'configuracoes', 'amigos', 'notificacoes', 'conquistas',
];

export const AXE_EXCEPTIONS: AxeException[] = [
  ...ALL_SCREENS.map((screen) => ({
    rule: 'document-title',
    screen,
    reason: 'As rotas não definem título de documento no web (sem <title> por tela).',
    owner: OWNER,
  })),
  ...['detalhe', 'notificacoes', 'conquistas'].map((screen) => ({
    rule: 'aria-required-attr',
    screen,
    reason: 'Checkbox e switch de Pressable/Switch do RN Web sem aria-checked; o estado só aparece no rótulo (dívida 19).',
    owner: OWNER,
  })),
  ...['notificacoes', 'conquistas'].map((screen) => ({
    rule: 'label',
    screen,
    reason: 'O <input> interno do Switch do RN Web fica sem rótulo dentro da linha que tem o rótulo.',
    owner: OWNER,
  })),
  ...['notificacoes', 'conquistas'].map((screen) => ({
    rule: 'nested-interactive',
    screen,
    reason: 'A linha com papel switch contém o Switch focável do RN Web.',
    owner: OWNER,
  })),
  ...['detalhe', 'perfil'].map((screen) => ({
    rule: 'label-content-name-mismatch',
    screen,
    reason: 'O nome acessível ("Marcar ... como assistido", "Conquistas, 0 de 5") não contém o texto visível.',
    owner: OWNER,
  })),
];
