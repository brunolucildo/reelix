// Manifest of the app's 23 screens (spec 0020; `nao-encontrada` from spec 0025, `conta-e-dados` from spec 0027, `pessoas-bloqueadas` from spec 0030): the route captured on Expo web, whether it needs a
// session, and which data states apply. Forms without remote data have no empty state; the
// reason is recorded so `design:audit` accepts the gap.
import { uuid } from './fixtures.mjs';

const severance = '95396';
const dune = '693134';

export const SCREENS = [
  { id: 'entrada', path: '/', auth: false, states: [], reason: 'Formulário sem dados remotos: o estado de erro é a validação inline e o toast de falha de login.' },
  { id: 'cadastro', path: '/sign-up', auth: false, states: [], reason: 'Formulário sem dados remotos.' },
  { id: 'recuperar-senha', path: '/forgot-password', auth: false, states: [], reason: 'Formulário sem dados remotos.' },
  { id: 'callback', path: '/auth/callback', auth: false, states: [], reason: 'Tela de passagem: sem parâmetros ela mostra o estado de erro, que é a própria captura.' },
  { id: 'redefinir-senha', path: '/auth/reset-password', auth: true, states: [], reason: 'Formulário sem dados remotos.' },
  { id: 'onboarding', path: '/onboarding', auth: true, states: ['loading', 'error'], reason: 'A lista de gêneros nunca é vazia (vem do provedor).' },
  { id: 'inicio', path: '/home', auth: true, states: ['loading', 'empty', 'error'] },
  { id: 'busca', path: `/search?query=ru&type=series`, auth: true, states: ['loading', 'empty', 'error'] },
  { id: 'titulo', path: `/title/tmdb/movie/${dune}`, auth: true, states: ['loading', 'empty', 'error'] },
  { id: 'episodio', path: `/episode/tmdb/${severance}/2/${uuid(`episode:${severance}:2:8`)}`, auth: true, states: ['loading', 'empty', 'error'] },
  { id: 'acompanhamento', path: '/tracking', auth: true, states: ['loading', 'empty', 'error'] },
  { id: 'listas', path: '/lists', auth: true, states: ['loading', 'empty', 'error'] },
  { id: 'minhas-avaliacoes', path: '/my-ratings', auth: true, states: ['loading', 'empty', 'error'] },
  { id: 'amigos', path: '/social', auth: true, states: ['loading', 'empty', 'error'] },
  { id: 'perfil-de-amigo', path: `/social-profile/${uuid('account:bruno')}`, auth: true, states: ['loading', 'empty', 'error'] },
  { id: 'notificacoes', path: '/notifications', auth: true, states: ['loading', 'empty', 'error'] },
  { id: 'conquistas', path: '/gamification', auth: true, states: ['loading', 'empty', 'error'] },
  { id: 'perfil', path: '/profile', auth: true, states: ['loading', 'error'], reason: 'O perfil próprio nunca é vazio: sem linha, mostra os valores de um perfil novo.' },
  { id: 'editar-perfil', path: '/edit-profile', auth: true, states: ['loading', 'error'], reason: 'O formulário nunca é vazio: sem linha, mostra os valores de um perfil novo.' },
  { id: 'configuracoes', path: '/settings', auth: true, states: [], reason: 'Lista fixa de atalhos, sem dados remotos.' },
  { id: 'conta-e-dados', path: '/account', auth: true, states: [], reason: 'Duas ações sem dados remotos: exportar e excluir a conta (a senha é pedida num diálogo).' },
  { id: 'pessoas-bloqueadas', path: '/blocked-people', auth: true, states: ['loading', 'empty', 'error'] },
  { id: 'nao-encontrada', path: '/nao-existe', auth: false, states: [], reason: 'Tela sem dados remotos: explica o endereço inexistente e oferece o caminho de volta.' },
];
