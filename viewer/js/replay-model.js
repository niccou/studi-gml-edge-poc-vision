// Pure logic of the replay page: no DOM, no Leaflet, so that `node --test` can check it
// (specs/001-visionneuse-replay/research.md R6). The page only displays what replay.json says
// (constitution, principle II).

/** Only replay file format this page can read (contracts/replay-format.md). */
export const FORMAT_VERSION = 1;

const STATE_LABELS = { OUT: 'Hors ZFE', APPROACH: 'Approche de la ZFE', IN: 'Dans la ZFE' };

/**
 * Distance to the edge as shown in the HUD: « 450 m » (to 10 m) under 1 000 m, « 2,0 km » (to 0.1 km)
 * from 1 000 m (data-model.md § Rendu du HUD). Display only: it never changes a decision.
 */
export function formatDistance(meters) {
  const tens = Math.round(meters / 10) * 10;
  if (tens < 1000) {
    return `${tens} m`;
  }
  return `${(meters / 1000).toFixed(1).replace('.', ',')} km`;
}

/** Speed of the trace in km/h, or « — km/h » when the trace has none (FR-003b). */
export function formatSpeed(kmh) {
  return kmh === null || kmh === undefined ? '— km/h' : `${Math.round(kmh)} km/h`;
}

/** « HH:mm:ss » part of a point time, which may be a full ISO 8601 date-time (D7). */
export function formatTime(text) {
  if (!text) {
    return '';
  }
  const match = /T(\d{2}:\d{2}:\d{2})/.exec(text);
  return match ? match[1] : text;
}

/**
 * What the HUD shows for the last reached point (FR-010, FR-010b, FR-010c): badge and centre follow the
 * alert level given by the engine. No route order, no score.
 */
export function hudView(point) {
  const distance = formatDistance(point.distanceToEdgeMeters);
  const view = {
    speed: formatSpeed(point.speedKmh),
    badge: { tone: 'green', text: 'Hors ZFE' },
    centre: { tone: 'none', title: '', subtitle: '' },
    mentionTop: 'calcul embarqué',
    mentionBottom: 'Score du trajet : à l’arrêt',
  };
  if (point.alertLevel === 1 || point.alertLevel === 2) {
    view.badge = { tone: 'orange', text: `ZFE ${distance}` };
  }
  if (point.alertLevel === 2) {
    view.centre = { tone: 'orange', title: `ZFE DANS ${distance}`, subtitle: '' };
  }
  if (point.alertLevel === 3) {
    view.badge = { tone: 'red', text: 'Dans la ZFE' };
    view.centre = { tone: 'red', title: 'VOUS ÊTES EN ZFE', subtitle: 'Entrée enregistrée · conduisez normalement' };
  }
  return view;
}

/** Index of the last point whose time is not after the clock (FR-009). O(log N). */
export function reachedIndex(points, clock) {
  let low = 0;
  let high = points.length - 1;
  while (low < high) {
    const middle = Math.ceil((low + high) / 2);
    if (points[middle].t <= clock) {
      low = middle;
    } else {
      high = middle - 1;
    }
  }
  return low;
}

/** Marker position: straight line between the reached point and the next one (FR-009). Display only. */
export function markerPosition(points, clock) {
  const index = reachedIndex(points, clock);
  const from = points[index];
  const to = points[index + 1];
  if (!to) {
    return { lat: from.lat, lon: from.lon };
  }
  const span = to.t - from.t;
  const ratio = span > 0 ? Math.min(1, Math.max(0, (clock - from.t) / span)) : 0;
  return { lat: from.lat + (to.lat - from.lat) * ratio, lon: from.lon + (to.lon - from.lon) * ratio };
}

/** State of the page at load and after R: paused on the first point, empty journal. */
export function initialState() {
  return { playing: false, speed: 1, clock: 0, reached: 0, journal: [], ended: false };
}

/** Journal lines written when the given point is reached, compared with the previous one (FR-013). */
export function journalLines(previous, point) {
  const time = formatTime(point.time);
  const lines = [];
  if (point.zfeState !== previous.zfeState) {
    lines.push(`${time} — ${STATE_LABELS[point.zfeState] ?? point.zfeState}`);
  }
  if (point.alertLevel !== previous.alertLevel) {
    lines.push(`${time} — Niveau d’alerte ${point.alertLevel}`);
  }
  if (point.harshBraking) {
    lines.push(`${time} — Freinage violent`);
  }
  return lines;
}

/** Last journal line: points, duration, brakings and how many could not be placed on the map. */
export function endLine(summary) {
  const brakings = summary.harshBrakingCount;
  const unplaced = summary.unplacedBrakingCount > 0 ? ` (${summary.unplacedBrakingCount} sans position sur la carte)` : '';
  const noun = brakings > 1 ? 'freinages violents' : 'freinage violent';
  return `Fin du trajet : ${summary.pointCount} points, ${summary.durationSeconds} s, ${brakings} ${noun}${unplaced}`;
}

/**
 * Moves the replay clock by `elapsedSeconds` of real time at the playing speed; writes the journal lines of
 * every point reached on the way; pauses on the last point at the end of the trip.
 */
export function advance(state, points, elapsedSeconds, summary = null) {
  if (!state.playing) {
    return state;
  }
  const end = points[points.length - 1].t;
  const clock = Math.min(end, state.clock + elapsedSeconds * state.speed);
  const reached = reachedIndex(points, clock);
  const journal = [...state.journal];
  if (state.clock <= 0 && clock > 0) {
    // The first point is reached at load: its braking is written when the replay starts.
    journal.push(...journalLines(points[0], points[0]));
  }
  for (let index = state.reached + 1; index <= reached; index++) {
    journal.push(...journalLines(points[index - 1], points[index]));
  }
  const ended = clock >= end;
  if (ended && summary) {
    journal.push(endLine(summary));
  }
  return { ...state, clock, reached, journal, ended, playing: ended ? false : state.playing };
}

const SPEEDS = { 1: 1, 2: 5, 3: 20 };

/** Tells whether the page handles this key (Space, 1, 2, 3, R), so that the browser does nothing else. */
export function isHandledKey(key) {
  return key === ' ' || key === 'r' || key === 'R' || key in SPEEDS;
}

/**
 * Keyboard of the demo (FR-014): Space plays or pauses, 1/2/3 set x1/x5/x20, R goes back to the first point,
 * paused, journal and marks cleared, speed kept. Any other key leaves the state unchanged.
 */
export function applyKey(state, key) {
  if (key === ' ') {
    return state.ended ? state : { ...state, playing: !state.playing };
  }
  if (key in SPEEDS) {
    return { ...state, speed: SPEEDS[key] };
  }
  if (key === 'r' || key === 'R') {
    return { ...initialState(), speed: state.speed };
  }
  return state;
}

/** Badge colour of an alert level given by the engine: 0 green, 1 and 2 orange, 3 red (FR-010b). */
export function badgeTone(alertLevel) {
  if (alertLevel === 3) {
    return 'red';
  }
  return alertLevel === 1 || alertLevel === 2 ? 'orange' : 'green';
}

/**
 * Colour of the dot of a GPS point on the map (D8): grey until the replay has reached it, then the badge
 * colour of its own level, kept until R. At load and after R (clock 0) every dot is grey.
 */
export function pointTone(points, index, state) {
  if (state.clock <= 0 || index > state.reached) {
    return 'grey';
  }
  return badgeTone(points[index].alertLevel);
}

/**
 * Indexes of the reached points that carry a harsh braking (FR-012, D3); a braking without a point
 * leaves no mark. Empty at load and after R (clock 0), like the dots of D8.
 */
export function brakingMarks(points, state) {
  if (state.clock <= 0) {
    return [];
  }
  const marks = [];
  for (let index = 0; index <= state.reached; index++) {
    if (points[index].harshBraking) {
      marks.push(index);
    }
  }
  return marks;
}

// --- Error messages (FR-017, contracts/viewer-ui.md § Messages d'erreur) --------------------
// Every text the page shows on an error is written here, so that it is tested; app.js only shows it.

/** Command that rewrites replay.json, recalled under every message about the replay file. */
export const REGENERATE_COMMAND = 'dotnet run --project src/GmlEdge.Replay -- --zone <zone.json> --gps <trace.json>';

const replayError = (text) => ({ text, command: REGENERATE_COMMAND });

/** Message for a failed request of /replay.json: HTTP status, or null when the server cannot be reached. */
export function loadErrorMessage(status) {
  if (status === 404) {
    return replayError('Fichier de rejeu introuvable.');
  }
  if (status === null || status === undefined) {
    return replayError('Fichier de rejeu inaccessible : serveur injoignable (l’exporteur est-il lancé ?).');
  }
  return replayError(`Fichier de rejeu inaccessible : réponse HTTP ${status}.`);
}

/** Banner shown over the map when OpenStreetMap tiles cannot be loaded. */
export function tileErrorBanner() {
  return 'Fond de carte indisponible';
}

const KINDS = {
  text: [(v) => typeof v === 'string', 'texte attendu'],
  textOrNull: [(v) => v === null || typeof v === 'string', 'texte ou null attendu'],
  number: [(v) => typeof v === 'number' && Number.isFinite(v), 'nombre attendu'],
  numberOrNull: [(v) => v === null || (typeof v === 'number' && Number.isFinite(v)), 'nombre ou null attendu'],
  integer: [(v) => Number.isInteger(v), 'entier attendu'],
  integerOrNull: [(v) => v === null || Number.isInteger(v), 'entier ou null attendu'],
  boolean: [(v) => typeof v === 'boolean', 'booléen attendu'],
  object: [(v) => typeof v === 'object' && v !== null && !Array.isArray(v), 'objet attendu'],
  list: [(v) => Array.isArray(v), 'liste attendue'],
};

class InvalidField extends Error {}

const fail = (path, problem) => {
  throw new InvalidField(`${path} ${problem}`);
};

// Checks that node[key] is present and of the given kind, then returns it.
function field(node, key, path, kind) {
  if (!(key in node)) {
    fail(path, 'absent');
  }
  const [isKind, expected] = KINDS[kind];
  if (!isKind(node[key])) {
    fail(path, expected);
  }
  return node[key];
}

function within(value, path, isAllowed, allowed) {
  if (value !== null && !isAllowed(value)) {
    fail(path, `hors de ses valeurs (${allowed})`);
  }
}

const atLeastZero = (path, value) => within(value, path, (v) => v >= 0, '≥ 0');

const oneOf = (path, value, values) => within(value, path, (v) => values.includes(v), values.join(', '));

function checkPoint(point, path, previous) {
  field(point, 'rank', `${path}.rank`, 'integer');
  field(point, 'id', `${path}.id`, 'textOrNull');
  field(point, 'time', `${path}.time`, 'textOrNull');
  const t = field(point, 't', `${path}.t`, 'number');
  within(field(point, 'lat', `${path}.lat`, 'number'), `${path}.lat`, (v) => v >= -90 && v <= 90, '−90 à 90');
  within(field(point, 'lon', `${path}.lon`, 'number'), `${path}.lon`, (v) => v >= -180 && v <= 180, '−180 à 180');
  atLeastZero(`${path}.speedKmh`, field(point, 'speedKmh', `${path}.speedKmh`, 'numberOrNull'));
  oneOf(`${path}.zfeState`, field(point, 'zfeState', `${path}.zfeState`, 'text'), ['OUT', 'APPROACH', 'IN']);
  oneOf(`${path}.zoneEvent`, field(point, 'zoneEvent', `${path}.zoneEvent`, 'text'), ['NONE', 'APPROACH', 'ENTRY', 'EXIT']);
  atLeastZero(`${path}.distanceToEdgeMeters`, field(point, 'distanceToEdgeMeters', `${path}.distanceToEdgeMeters`, 'number'));
  within(field(point, 'alertLevel', `${path}.alertLevel`, 'integer'), `${path}.alertLevel`, (v) => v >= 0 && v <= 3, '0 à 3');
  field(point, 'harshBraking', `${path}.harshBraking`, 'boolean');
  if (previous === null && t !== 0) {
    fail(`${path}.t`, '0 attendu pour le premier point');
  }
  if (previous !== null && t < previous.t) {
    fail(`${path}.t`, 'heure qui recule');
  }
}

function checkReplay(replay) {
  const engine = field(replay, 'engine', 'engine', 'object');
  field(engine, 'tag', 'engine.tag', 'text');
  field(engine, 'commit', 'engine.commit', 'text');

  const parameters = field(replay, 'parameters', 'parameters', 'object');
  for (const key of ['level1WarnDistanceMeters', 'level2WarnDistanceMeters', 'brakingThresholdMps2', 'smoothingWindowMs', 'refractoryPeriodMs']) {
    field(parameters, key, `parameters.${key}`, 'number');
  }
  if (parameters.level2WarnDistanceMeters >= parameters.level1WarnDistanceMeters) {
    fail('parameters.level2WarnDistanceMeters', 'doit être inférieure à level1WarnDistanceMeters');
  }

  const zone = field(replay, 'zone', 'zone', 'object');
  field(zone, 'name', 'zone.name', 'text');
  const vertices = field(zone, 'vertices', 'zone.vertices', 'list');
  vertices.forEach((vertex, index) => {
    const isPair = Array.isArray(vertex) && vertex.length === 2 && vertex.every((v) => typeof v === 'number' && Number.isFinite(v));
    if (!isPair) {
      fail(`zone.vertices[${index}]`, 'paire [lat, lon] attendue');
    }
  });
  if (vertices.length < 3) {
    fail('zone.vertices', 'au moins 3 sommets attendus');
  }
  field(zone, 'closedAutomatically', 'zone.closedAutomatically', 'boolean');

  const points = field(replay, 'points', 'points', 'list');
  if (points.length < 2) {
    fail('points', 'au moins 2 points attendus');
  }
  points.forEach((point, index) => {
    const path = `points[${index}]`;
    if (!KINDS.object[0](point)) {
      fail(path, 'objet attendu');
    }
    checkPoint(point, path, index === 0 ? null : points[index - 1]);
  });

  field(replay, 'brakings', 'brakings', 'list').forEach((braking, index) => {
    const path = `brakings[${index}]`;
    if (!KINDS.object[0](braking)) {
      fail(path, 'objet attendu');
    }
    field(braking, 'timestamp', `${path}.timestamp`, 'text');
    field(braking, 'accelerationYMps2', `${path}.accelerationYMps2`, 'number');
    field(braking, 'pointRank', `${path}.pointRank`, 'integerOrNull');
  });

  const summary = field(replay, 'summary', 'summary', 'object');
  atLeastZero('summary.pointCount', field(summary, 'pointCount', 'summary.pointCount', 'integer'));
  atLeastZero('summary.durationSeconds', field(summary, 'durationSeconds', 'summary.durationSeconds', 'number'));
  const byState = field(summary, 'pointsByState', 'summary.pointsByState', 'object');
  for (const key of ['OUT', 'APPROACH', 'IN']) {
    atLeastZero(`summary.pointsByState.${key}`, field(byState, key, `summary.pointsByState.${key}`, 'integer'));
  }
  atLeastZero('summary.harshBrakingCount', field(summary, 'harshBrakingCount', 'summary.harshBrakingCount', 'integer'));
  oneOf('summary.accelerometer', field(summary, 'accelerometer', 'summary.accelerometer', 'text'), ['present', 'absent']);
  atLeastZero('summary.unplacedBrakingCount', field(summary, 'unplacedBrakingCount', 'summary.unplacedBrakingCount', 'integer'));
}

/**
 * Reads and checks the text of replay.json against contracts/replay-format.md § Règles before anything is
 * shown. Returns { replay } when valid, otherwise { error: { text, command } }. Unknown fields are ignored.
 */
export function validateReplay(text) {
  if (text.trim() === '') {
    return { error: replayError('Fichier de rejeu illisible : fichier vide.') };
  }
  let replay;
  try {
    replay = JSON.parse(text);
  } catch (exception) {
    return { error: replayError(`Fichier de rejeu illisible : ${exception.message.replace(/\.$/, '')}.`) };
  }
  if (!KINDS.object[0](replay)) {
    return { error: replayError('Fichier de rejeu invalide : le fichier n’est pas un objet JSON.') };
  }
  if (!('formatVersion' in replay)) {
    return { error: replayError('Fichier de rejeu invalide : formatVersion absent.') };
  }
  if (replay.formatVersion !== FORMAT_VERSION) {
    return { error: replayError(`Version de format inconnue : ${JSON.stringify(replay.formatVersion)} (attendue : ${FORMAT_VERSION}).`) };
  }
  try {
    checkReplay(replay);
  } catch (exception) {
    if (exception instanceof InvalidField) {
      return { error: replayError(`Fichier de rejeu invalide : ${exception.message}.`) };
    }
    throw exception;
  }
  return { replay };
}

// --- Replay choice (FR-020): GitHub Pages serves the demo replays, the local server replay.json -------

/** Demo replays published with the page, by their ?replay= name (lyon-1hz: simulated 1 Hz trace; lyon-reel: same trace, official zone). */
export const PUBLISHED_REPLAYS = {
  lyon: 'replays/lyon.json',
  'lyon-1hz': 'replays/lyon-1hz.json',
  'lyon-reel': 'replays/lyon-reel.json',
  'lille-fictif': 'replays/lille-fictif.json',
};

/**
 * Files to try, in order, for the query string of the page: ?replay=<name> gives that demo replay;
 * without it, the local replay.json, then Lyon (the next one only when the previous answers 404).
 * Paths are relative, so the page works on localhost and under the GitHub Pages folder.
 */
export function replaySources(search) {
  const name = new URLSearchParams(search).get('replay');
  if (!name) {
    return { urls: ['replay.json', PUBLISHED_REPLAYS.lyon] };
  }
  if (Object.hasOwn(PUBLISHED_REPLAYS, name)) {
    return { urls: [PUBLISHED_REPLAYS[name]] };
  }
  const allowed = Object.keys(PUBLISHED_REPLAYS).join(', ');
  return { error: { text: `Rejeu inconnu : « ${name} » (valeurs admises : ${allowed}).`, command: null } };
}
