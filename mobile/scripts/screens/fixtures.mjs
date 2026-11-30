// Simulated API used only to capture screens on Expo web (spec 0020). The shapes follow the
// backend golden responses (backend/Reelix.UnitTests/Characterization/Golden/0015 and 0016) and
// the app's zod schemas; the content is a small, plausible catalog. Never shipped in the app.
import { createHash } from 'node:crypto';

const NOW = '2030-06-15T21:00:00+00:00';

/** Deterministic UUID for a name, so captures are stable between runs. */
export function uuid(name) {
  const hex = createHash('sha1').update(name).digest('hex');
  return `${hex.slice(0, 8)}-${hex.slice(8, 12)}-4${hex.slice(13, 16)}-8${hex.slice(17, 20)}-${hex.slice(20, 32)}`;
}

export const ME = uuid('account:ana');

const TITLES = [
  { ext: '95396', type: 'series', title: 'Ruptura', original: 'Severance', date: '2022-02-17', genres: ['Drama', 'Ficção científica'], overview: 'Funcionários de uma empresa misteriosa passam por um procedimento que separa as memórias do trabalho das da vida pessoal.', hue: 205 },
  { ext: '136315', type: 'series', title: 'O Urso', original: 'The Bear', date: '2022-06-23', genres: ['Comédia', 'Drama'], overview: 'Um chef premiado volta a Chicago para tocar a lanchonete da família depois de uma perda.', hue: 28 },
  { ext: '100088', type: 'series', title: 'The Last of Us', original: 'The Last of Us', date: '2023-01-15', genres: ['Drama', 'Ficção científica'], overview: 'Joel precisa atravessar um país devastado levando Ellie, que pode ser a chave para uma cura.', hue: 110 },
  { ext: '94997', type: 'series', title: 'A Casa do Dragão', original: 'House of the Dragon', date: '2022-08-21', genres: ['Drama', 'Fantasia'], overview: 'Duzentos anos antes de Game of Thrones, a casa Targaryen se divide numa guerra pela sucessão.', hue: 350 },
  { ext: '693134', type: 'movie', title: 'Duna: Parte Dois', original: 'Dune: Part Two', date: '2024-02-27', runtime: 166, genres: ['Ficção científica', 'Aventura'], overview: 'Paul Atreides se une aos Fremen enquanto busca vingança contra os conspiradores que destruíram sua família.', hue: 35 },
  { ext: '872585', type: 'movie', title: 'Oppenheimer', original: 'Oppenheimer', date: '2023-07-19', runtime: 180, genres: ['Drama', 'História'], overview: 'A história do físico que liderou o desenvolvimento da bomba atômica.', hue: 18 },
  { ext: '792307', type: 'movie', title: 'Pobres Criaturas', original: 'Poor Things', date: '2023-12-07', runtime: 141, genres: ['Comédia', 'Romance'], overview: 'Bella Baxter, trazida de volta à vida por um cientista excêntrico, foge para descobrir o mundo.', hue: 290 },
  { ext: '1022789', type: 'movie', title: 'Divertida Mente 2', original: 'Inside Out 2', date: '2024-06-11', runtime: 96, genres: ['Animação', 'Família'], overview: 'Riley entra na adolescência e novas emoções chegam à sala de controle.', hue: 260 },
];

const byExt = new Map(TITLES.map((t) => [t.ext, t]));
const titleId = (t) => uuid(`title:${t.ext}`);
const series = TITLES.filter((t) => t.type === 'series');
const movies = TITLES.filter((t) => t.type === 'movie');

function details(t) {
  return {
    id: titleId(t),
    provider: 'tmdb',
    externalId: t.ext,
    contentType: t.type,
    title: t.title,
    originalTitle: t.original,
    overview: t.overview,
    genres: t.genres,
    releaseDate: t.date,
    originalLanguage: 'en',
    runtimeMinutes: t.runtime ?? null,
    posterUrl: `https://image.tmdb.org/t/p/w500/${t.ext}.svg`,
    backdropUrl: `https://image.tmdb.org/t/p/w1280/${t.ext}-backdrop.svg`,
  };
}

const listItem = (t, index, extra = {}) => ({
  titleId: titleId(t),
  contentType: t.type,
  provider: 'tmdb',
  externalId: t.ext,
  addedAt: `2030-06-1${index}T20:00:00+00:00`,
  position: null,
  ...extra,
});

const page = (items, totalCount = items.length) => ({ items, page: 1, pageSize: 20, totalCount });

function episodes(t, season, count = 8) {
  return Array.from({ length: count }, (_, i) => ({
    id: uuid(`episode:${t.ext}:${season}:${i + 1}`),
    externalId: `${t.ext}${season}${i + 1}`,
    episodeNumber: i + 1,
    title: `Episódio ${i + 1}`,
    overview: null,
    releaseDate: `2025-0${Math.min(9, i + 1)}-1${season}`,
    runtimeMinutes: 52,
    stillUrl: null,
  }));
}

const achievement = (code, title, description, current, threshold) => ({
  code,
  title,
  description,
  currentValue: current,
  threshold,
  isEarned: current >= threshold,
  isMetadataIncomplete: false,
  status: current >= threshold ? 'earned' : null,
  firstEarnedAt: current >= threshold ? '2030-05-02T20:00:00+00:00' : null,
  lastRevokedAt: null,
  reactivatedAt: null,
});

const statistics = {
  periodStart: '2030-06-01T00:00:00+00:00',
  periodEnd: '2030-07-01T00:00:00+00:00',
  moviesWatched: 14,
  episodesWatched: 86,
  seriesExplored: 6,
  genresExplored: 11,
  moviesMissingGenreMetadata: 0,
  itemsWithRuntime: 96,
  itemsWithoutRuntime: 4,
  estimatedWatchMinutes: 6420,
  estimatedWatchHours: 107,
  runtimeSources: ['tmdb'],
  runtimeMetadataVersion: 1,
  runtimeMetadataUpdatedAt: NOW,
  confirmedWatchMinutes: null,
  calculatedAt: NOW,
  runtimeCoverage: 0.96,
};

const friends = [
  { id: uuid('account:bruno'), name: 'Bruno Lima', avatar: 'noir' },
  { id: uuid('account:carla'), name: 'Carla Mendes', avatar: 'cosmic' },
  { id: uuid('account:diego'), name: 'Diego Souza', avatar: null },
];

/** The populated response of a request, or undefined when the screen does not need it. */
function populated(method, path, query, body, screen) {
  const m = (pattern) => path.match(pattern);
  let match;
  if (path === '/api/v1/auth/me') return { id: ME, email: 'ana@example.com', createdAt: '2030-01-10T12:00:00+00:00', deletionScheduledFor: null };
  if (path === '/api/v1/onboarding' && method === 'GET') {
    return screen === 'onboarding'
      ? { isComplete: false, currentStep: 'genres', movieGenreIds: [18, 878], seriesGenreIds: [], favoriteMovieIds: [], favoriteSeriesIds: [] }
      : { isComplete: true, currentStep: 'completed', movieGenreIds: [18, 878], seriesGenreIds: [18], favoriteMovieIds: [], favoriteSeriesIds: [] };
  }
  if (path === '/api/v1/profile') {
    return { displayName: 'Ana Souza', biography: 'Séries de ficção científica e dramas de cozinha.', avatarUrl: null, profileIsPublic: true, favoritesArePublic: true, watchHistoryIsPublic: false, isDiscoverable: true, watchHistorySharedWithFriends: true, favoritesSharedWithFriends: true, ratingsSharedWithFriends: true, avatarKey: 'comedy' };
  }
  if (path === '/api/v1/notifications/inbox/unread-count') return { count: 3 };
  if (path === '/api/v1/notifications/preferences') return { socialEnabled: true, newEpisodeEnabled: true, premiereEnabled: false };
  if (path === '/api/v1/notifications/inbox') {
    const items = [
      ['social', 'Bruno aceitou seu pedido de amizade', 'Agora vocês veem as atividades um do outro.', null, '2030-06-15T19:40:00+00:00'],
      ['newEpisode', 'Novo episódio de Ruptura', 'T2 E9 está disponível.', null, '2030-06-15T12:00:00+00:00'],
      ['social', 'Carla quer ser sua amiga', 'Responda em Amigos.', null, '2030-06-14T22:10:00+00:00'],
      ['premiere', 'O Urso estreia a temporada 4', 'A nova temporada começa hoje.', '2030-06-13T09:00:00+00:00', '2030-06-13T08:00:00+00:00'],
    ].map(([category, title, text, readAt, createdAt], i) => ({ id: uuid(`notification:${i}`), category, title, body: text, deepLink: category === 'social' ? '/social' : '/notifications', createdAt, readAt }));
    return { items, nextCursor: null };
  }
  if (path === '/api/v1/catalog/search') {
    const term = (query.get('query') ?? '').toLowerCase();
    const type = query.get('type');
    return { items: TITLES.filter((t) => (!type || type === 'multi' || t.type === type) && (!term || t.title.toLowerCase().includes(term) || t.original.toLowerCase().includes(term))).map(details), page: 1, totalPages: 1, totalResults: TITLES.length, provider: 'tmdb', contentType: type ?? 'multi' };
  }
  if (path === '/api/v1/catalog/discover') {
    const type = query.get('type') ?? 'movie';
    const pool = type === 'series' ? series : movies;
    return { items: pool.map(details), page: 1, totalPages: 1, totalResults: pool.length, provider: 'tmdb', contentType: type, category: query.get('section') ?? 'popular' };
  }
  if (path === '/api/v1/catalog/genres') return [{ id: 18, name: 'Drama' }, { id: 878, name: 'Ficção científica' }, { id: 35, name: 'Comédia' }, { id: 28, name: 'Ação' }, { id: 16, name: 'Animação' }, { id: 10749, name: 'Romance' }];
  if ((match = m(/^\/api\/v1\/catalog\/tmdb\/series\/([^/]+)\/seasons\/(\d+)$/))) {
    const t = byExt.get(match[1]) ?? series[0];
    const season = Number(match[2]);
    return { id: uuid(`season:${t.ext}:${season}`), seriesId: titleId(t), provider: 'tmdb', externalSeriesId: t.ext, title: `Temporada ${season}`, seasonNumber: season, releaseDate: '2025-01-17', episodes: episodes(t, season) };
  }
  if ((match = m(/^\/api\/v1\/catalog\/tmdb\/series\/([^/]+)\/seasons$/))) return [{ seasonNumber: 1, title: 'Temporada 1', releaseDate: '2022-02-17' }, { seasonNumber: 2, title: 'Temporada 2', releaseDate: '2025-01-17' }];
  if ((match = m(/^\/api\/v1\/catalog\/tmdb\/(movie|series)\/([^/]+)$/))) return details(byExt.get(match[2]) ?? (match[1] === 'movie' ? movies[0] : series[0]));
  if (path === '/api/v1/favorites') return page([listItem(series[0], 1), listItem(movies[0], 2), listItem(movies[2], 3)]);
  if (path === '/api/v1/watchlist') return page([listItem(movies[1], 4), listItem(series[3], 5), listItem(movies[3], 6)]);
  if (path === '/api/v1/lists' && method === 'GET') {
    return page([
      { id: uuid('list:1'), name: 'Para ver no fim de semana', description: 'Filmes longos para sábado.', createdAt: '2030-06-01T20:00:00+00:00', updatedAt: '2030-06-14T20:00:00+00:00', totalCount: 4 },
      { id: uuid('list:2'), name: 'Ficção científica', description: null, createdAt: '2030-05-20T20:00:00+00:00', updatedAt: '2030-06-10T20:00:00+00:00', totalCount: 3 },
    ]);
  }
  if ((match = m(/^\/api\/v1\/lists\/([^/]+)$/)) && method === 'GET') {
    return { list: { id: match[1], name: 'Para ver no fim de semana', description: 'Filmes longos para sábado.', createdAt: '2030-06-01T20:00:00+00:00', updatedAt: '2030-06-14T20:00:00+00:00', totalCount: 3 }, titles: page(movies.slice(0, 3).map((t, i) => listItem(t, i + 1, { position: i }))) };
  }
  if (path === '/api/v1/title-status') return (body?.titleIds ?? []).map((id, i) => ({ titleId: id, isFavorite: i % 2 === 0, isInWatchlist: i % 3 === 0 }));
  if (path === '/api/v1/tracking/series') {
    return page(series.slice(0, 3).map((t, i) => ({ seriesId: titleId(t), watchedEpisodeCount: [16, 1, 7][i], provider: 'tmdb', externalId: t.ext, latestEpisodeId: uuid(`episode:${t.ext}:2:${[8, 1, 7][i]}`), knownSeasonNumbers: [1, 2] })));
  }
  if (path === '/api/v1/tracking/history') {
    return page([
      { id: uuid('history:1'), type: 'episode', targetId: uuid(`episode:${series[0].ext}:2:8`), seriesId: titleId(series[0]), watchedAt: '2030-06-15T20:30:00+00:00', provider: 'tmdb', externalId: `${series[0].ext}28`, seriesExternalId: series[0].ext },
      { id: uuid('history:2'), type: 'movie', targetId: titleId(movies[0]), seriesId: null, watchedAt: '2030-06-14T22:00:00+00:00', provider: 'tmdb', externalId: movies[0].ext, seriesExternalId: null },
      { id: uuid('history:3'), type: 'episode', targetId: uuid(`episode:${series[1].ext}:2:1`), seriesId: titleId(series[1]), watchedAt: '2030-06-13T21:00:00+00:00', provider: 'tmdb', externalId: `${series[1].ext}21`, seriesExternalId: series[1].ext },
    ]);
  }
  if ((match = m(/^\/api\/v1\/tracking\/series\/([^/]+)\/progress$/))) return { seriesId: match[1], watchedEpisodeCount: 16, availableEpisodeCount: 18, progressPercentage: 88.89, isComplete: false, pendingEpisodeCount: 2 };
  if ((match = m(/^\/api\/v1\/tracking\/series\/([^/]+)\/seasons\/(\d+)\/progress$/))) return { seriesId: match[1], seasonId: uuid(`season:${match[1]}:${match[2]}`), seasonNumber: Number(match[2]), watchedEpisodeCount: 6, availableEpisodeCount: 8, pendingEpisodeCount: 2, progressPercentage: 75, isComplete: false };
  if ((match = m(/^\/api\/v1\/tracking\/series\/([^/]+)\/seasons\/(\d+)\/episodes\/pending$/))) return [7, 8].map((n) => ({ episodeId: uuid(`episode:${match[1]}:${match[2]}:${n}`), episodeNumber: n, title: `Episódio ${n}`, releaseDate: '2025-03-07' }));
  if (m(/^\/api\/v1\/tracking\/movies\/[^/]+$/) && method === 'GET') return true;
  if (path === '/api/v1/ratings/mine') {
    return page([
      { id: uuid('rating:1'), targetId: titleId(movies[0]), targetType: 'movie', score: 4.5, audience: 'public', updatedAt: '2030-06-14T22:30:00+00:00', provider: 'tmdb', externalId: movies[0].ext, seriesExternalId: null },
      { id: uuid('rating:2'), targetId: titleId(series[0]), targetType: 'series', score: 5, audience: 'public', updatedAt: '2030-06-10T22:30:00+00:00', provider: 'tmdb', externalId: series[0].ext, seriesExternalId: null },
      { id: uuid('rating:3'), targetId: titleId(movies[2]), targetType: 'movie', score: 3, audience: 'private', updatedAt: '2030-06-02T22:30:00+00:00', provider: 'tmdb', externalId: movies[2].ext, seriesExternalId: null },
    ]);
  }
  if ((match = m(/^\/api\/v1\/ratings\/(movie|series|episode)\/([^/]+)$/))) return { targetId: match[2], targetType: match[1], averageScore: 4.2, publicCount: 128, myRating: { id: uuid('rating:own'), score: 4.5, audience: 'public', createdAt: '2030-06-14T22:30:00+00:00', updatedAt: '2030-06-14T22:30:00+00:00' } };
  if ((match = m(/^\/api\/v1\/comments\/(movie|series|episode)\/([^/]+)$/)) && method === 'GET') {
    const comment = (i, author, content, extra = {}) => ({ id: uuid(`comment:${i}`), targetId: match[2], targetType: match[1], seriesId: null, authorName: author, content, containsSpoiler: false, possibleSpoiler: false, audience: 'public', moderationStatus: 'published', isOwn: false, createdAt: `2030-06-1${4 - i}T21:00:00+00:00`, updatedAt: `2030-06-1${4 - i}T21:00:00+00:00`, authorAvatarKey: null, ...extra });
    return { items: [comment(0, 'Bruno Lima', 'A trilha sonora segura o filme inteiro. Vi no cinema e valeu cada minuto.', { authorAvatarKey: 'noir' }), comment(1, 'Carla Mendes', null, { containsSpoiler: true, authorAvatarKey: 'cosmic' }), comment(2, 'Você', 'Quero rever com legenda.', { isOwn: true, audience: 'private' })], page: 1, pageSize: 20, totalCount: 3 };
  }
  if (path === '/api/v1/social/feed' || m(/^\/api\/v1\/social\/friends\/[^/]+\/activities$/)) {
    const act = (i, f, type, t, at) => ({ id: uuid(`activity:${i}`), actorAccountId: f.id, actorDisplayName: f.name, activityType: type, targetId: titleId(t), targetType: type === 'movieWatched' ? 'movie' : t.type === 'series' && type === 'ratingUpdated' ? 'series' : type === 'episodeWatched' ? 'episode' : 'movie', provider: 'tmdb', externalId: t.ext, occurredAt: at, actorAvatarKey: f.avatar });
    return { items: [act(1, friends[0], 'movieWatched', movies[1], '2030-06-15T20:10:00+00:00'), act(2, friends[1], 'ratingUpdated', series[1], '2030-06-15T18:00:00+00:00'), act(3, friends[0], 'episodeWatched', series[2], '2030-06-14T23:00:00+00:00'), act(4, friends[2], 'ratingUpdated', movies[3], '2030-06-13T19:30:00+00:00')], nextCursor: null };
  }
  if (path === '/api/v1/social/friends') return { items: friends.map((f, i) => ({ relationshipId: uuid(`friendship:${i}`), accountId: f.id, displayName: f.name, since: `2030-0${5 - i}-10T20:00:00+00:00` })), nextCursor: null };
  if (path === '/api/v1/social/friend-requests' && method === 'GET') return { items: [{ relationshipId: uuid('request:1'), accountId: uuid('account:eva'), displayName: 'Eva Rocha', createdAt: '2030-06-15T10:00:00+00:00' }], nextCursor: null };
  if (path === '/api/v1/social/users') return [{ accountId: uuid('account:eva'), displayName: 'Eva Rocha', relationshipStatus: 'pending', relationshipId: uuid('request:1'), requestSentByMe: false }, { accountId: uuid('account:fabio'), displayName: 'Fábio Nunes', relationshipStatus: null, relationshipId: null, requestSentByMe: false }];
  if ((match = m(/^\/api\/v1\/social\/friends\/([^/]+)\/profile$/))) {
    return { accountId: match[1], displayName: 'Bruno Lima', biography: 'Cinema coreano, ficção científica e qualquer coisa do Villeneuve.', favorites: [movies[0], series[0], movies[1]].map((t) => ({ titleId: titleId(t), contentType: t.type, provider: 'tmdb', externalId: t.ext })), relationshipStatus: 'accepted', relationshipId: uuid('friendship:0'), requestSentByMe: false, isSelf: false, favoritesShared: true, watchHistoryShared: true, ratingsShared: true, avatarKey: 'noir' };
  }
  if (path === '/api/v1/blocks' && method === 'GET') {
    return [
      { accountId: uuid('account:gael'), displayName: 'Gael Prado', avatarKey: 'robot', blockedAt: '2030-06-10T20:00:00+00:00' },
      { accountId: uuid('account:helena'), displayName: 'Helena Reis', avatarKey: null, blockedAt: '2030-05-21T18:30:00+00:00' },
    ];
  }
  if (path === '/api/v1/gamification/preferences') return { badgesPublic: true, rankingEnabled: true, updatedAt: NOW };
  if (path === '/api/v1/gamification/dashboard') {
    return { preferences: { badgesPublic: true, rankingEnabled: true, updatedAt: NOW }, lifetimeStatistics: { ...statistics, periodStart: '2029-01-01T00:00:00+00:00' }, achievements: [achievement('first-movie', 'Primeiro filme', 'Registre seu primeiro filme assistido.', 14, 1), achievement('cinephile', 'Cinéfilo', 'Registre 10 filmes distintos como assistidos.', 14, 10), achievement('first-marathon', 'Maratona inicial', 'Registre 10 episódios distintos como assistidos.', 86, 10), achievement('series-in-focus', 'Séries em foco', 'Assista a pelo menos um episódio em três séries distintas.', 2, 3), achievement('genre-explorer', 'Explorador de gêneros', 'Assista a filmes de cinco gêneros canônicos distintos.', 4, 5)] };
  }
  if (path === '/api/v1/gamification/statistics') return statistics;
  if (path === '/api/v1/gamification/friends/ranking') return { isEnabled: true, periodStart: statistics.periodStart, periodEnd: statistics.periodEnd, totalParticipants: 4, items: [{ position: 1, accountId: friends[0].id, displayName: friends[0].name, moviesWatched: 9 }, { position: 2, accountId: ME, displayName: 'Ana Souza', moviesWatched: 7 }, { position: 3, accountId: friends[1].id, displayName: friends[1].name, moviesWatched: 4 }], nextCursor: null };
  if (m(/^\/api\/v1\/gamification\/users\/[^/]+\/badges$/)) return { isPublic: true, badges: [{ code: 'cinephile', title: 'Cinéfilo', description: 'Registre 10 filmes distintos como assistidos.', firstEarnedAt: '2030-05-02T20:00:00+00:00' }] };
  if (method !== 'GET') return {};
  return undefined;
}

/** Empties every list of a response (items, arrays, counts and cursors), keeping its shape. */
function emptied(value) {
  if (Array.isArray(value)) return [];
  if (value === null || typeof value !== 'object') return value;
  const result = {};
  for (const [key, inner] of Object.entries(value)) {
    if (key === 'totalCount' || key === 'totalResults' || key === 'count' || key === 'totalParticipants') result[key] = 0;
    else if (key === 'nextCursor') result[key] = null;
    else result[key] = emptied(inner);
  }
  return result;
}

const ALWAYS_LIVE = new Set(['/api/v1/auth/me', '/api/v1/onboarding', '/api/v1/profile']);

/**
 * How the simulated API answers a request in a given state: `populated`, `empty` (lists empty),
 * `error` (500 problem) or `loading` (never answers). Session and onboarding always answer, so
 * the screen itself is reached.
 */
export function answer({ method, path, query, body, state, screen }) {
  // The profile screens are the ones whose own data is the profile: there it follows the state.
  const ownsProfile = path === '/api/v1/profile' && (screen === 'perfil' || screen === 'editar-perfil');
  const live = ALWAYS_LIVE.has(path) && method === 'GET' && !ownsProfile;
  const effective = live ? 'populated' : state;
  if (effective === 'loading') return { hang: true };
  if (effective === 'error') {
    return { status: 500, contentType: 'application/problem+json', body: { type: 'https://tools.ietf.org/html/rfc9110#section-15.6.1', title: 'An error occurred while processing your request.', status: 500 } };
  }
  const data = populated(method, path, query, body, screen);
  if (data === undefined) return { status: 404, contentType: 'application/problem+json', body: { title: 'Not Found', status: 404 } };
  return { status: 200, contentType: 'application/json', body: effective === 'empty' && method === 'GET' ? emptied(data) : data };
}

/** A poster or backdrop drawn for a title (the capture has no network to TMDB). */
export function posterSvg(file) {
  const ext = file.replace(/-backdrop$/, '');
  const t = byExt.get(ext);
  const hue = t?.hue ?? 0;
  const backdrop = file.endsWith('-backdrop');
  const [w, h] = backdrop ? [1280, 720] : [500, 750];
  const title = (t?.original ?? 'Reelix').replace(/&/g, '&amp;');
  return `<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}" viewBox="0 0 ${w} ${h}"><defs><linearGradient id="g" x1="0" y1="0" x2="0.6" y2="1"><stop offset="0" stop-color="hsl(${hue},55%,34%)"/><stop offset="1" stop-color="hsl(${hue},45%,9%)"/></linearGradient></defs><rect width="${w}" height="${h}" fill="url(#g)"/><circle cx="${w * 0.72}" cy="${h * 0.32}" r="${h * 0.22}" fill="hsl(${hue},70%,55%)" opacity="0.35"/>${backdrop ? '' : `<text x="36" y="${h - 60}" font-family="Georgia, serif" font-size="46" font-weight="700" fill="#fff">${title}</text>`}</svg>`;
}
