import { test } from 'node:test';
import assert from 'node:assert/strict';
import * as model from '../js/replay-model.js';

test('the module reads format version 1', () => {
  assert.equal(model.FORMAT_VERSION, 1);
});

// --- Helpers -------------------------------------------------------------

const point = (overrides = {}) => ({
  rank: 1, id: '1', time: '08:00:00', t: 0, lat: 45.81, lon: 4.75, speedKmh: null,
  zfeState: 'OUT', zoneEvent: 'NONE', distanceToEdgeMeters: 5116, alertLevel: 0, harshBraking: false,
  ...overrides,
});

const lyonPoints = () => [
  point({ rank: 1, time: '08:00:00', t: 0, lat: 45.81, lon: 4.75, distanceToEdgeMeters: 5116 }),
  point({ rank: 2, time: '08:00:10', t: 10, lat: 45.8, lon: 4.78, distanceToEdgeMeters: 2712 }),
  point({ rank: 3, time: '08:00:20', t: 20, lat: 45.785, lon: 4.805, zfeState: 'APPROACH', zoneEvent: 'APPROACH', distanceToEdgeMeters: 451, alertLevel: 2 }),
  point({ rank: 4, time: '08:00:30', t: 30, lat: 45.76, lon: 4.8357, zfeState: 'IN', zoneEvent: 'ENTRY', distanceToEdgeMeters: 2281, alertLevel: 3 }),
  point({ rank: 5, time: '08:00:40', t: 40, lat: 45.75, lon: 4.85, zfeState: 'IN', distanceToEdgeMeters: 1003, alertLevel: 3 }),
];

// --- T019: HUD rendering (FR-010, FR-010b, FR-010c, SC-008) ---------------

test('formatDistance rounds to 10 m under 1 000 m, to 0.1 km above', () => {
  assert.equal(model.formatDistance(451), '450 m');
  assert.equal(model.formatDistance(455), '460 m');
  assert.equal(model.formatDistance(995), '1,0 km');
  assert.equal(model.formatDistance(2000), '2,0 km');
  assert.equal(model.formatDistance(1849), '1,8 km');
});

test('formatSpeed shows a dash without speed', () => {
  assert.equal(model.formatSpeed(null), '— km/h');
  assert.equal(model.formatSpeed(49.6), '50 km/h');
});

test('formatTime keeps a clock time and cuts an ISO date-time to the time', () => {
  assert.equal(model.formatTime('08:00:20'), '08:00:20');
  assert.equal(model.formatTime('2026-12-26T12:53:20+01:00'), '12:53:20');
  assert.equal(model.formatTime(null), '');
});

test('hudView level 0: green badge, empty centre', () => {
  const view = model.hudView(point());
  assert.deepEqual(view.badge, { tone: 'green', text: 'Hors ZFE' });
  assert.deepEqual(view.centre, { tone: 'none', title: '', subtitle: '' });
});

test('hudView level 1: orange badge with the distance, empty centre', () => {
  const view = model.hudView(point({ alertLevel: 1, distanceToEdgeMeters: 1990 }));
  assert.deepEqual(view.badge, { tone: 'orange', text: 'ZFE 2,0 km' });
  assert.equal(view.centre.tone, 'none');
});

test('hudView level 2: orange badge and orange centre « ZFE DANS 450 m »', () => {
  const view = model.hudView(point({ zfeState: 'APPROACH', alertLevel: 2, distanceToEdgeMeters: 451 }));
  assert.deepEqual(view.badge, { tone: 'orange', text: 'ZFE 450 m' });
  assert.deepEqual(view.centre, { tone: 'orange', title: 'ZFE DANS 450 m', subtitle: '' });
});

test('hudView level 3: red badge and fixed red centre', () => {
  const view = model.hudView(point({ zfeState: 'IN', alertLevel: 3 }));
  assert.deepEqual(view.badge, { tone: 'red', text: 'Dans la ZFE' });
  assert.deepEqual(view.centre, {
    tone: 'red', title: 'VOUS ÊTES EN ZFE', subtitle: 'Entrée enregistrée · conduisez normalement',
  });
});

test('hudView shows the speed, the fixed mentions and never a route order nor a score', () => {
  for (const alertLevel of [0, 1, 2, 3]) {
    const view = model.hudView(point({ alertLevel, speedKmh: 30 }));
    assert.equal(view.speed, '30 km/h');
    assert.equal(view.mentionTop, 'calcul embarqué');
    assert.equal(view.mentionBottom, 'Score du trajet : à l’arrêt');
    const text = JSON.stringify(view);
    assert.doesNotMatch(text, /Sortez/i);
    assert.ok(!('score' in view), 'no score value in the HUD');
  }
});

// --- T020: clock and marker (FR-009) ---------------------------------------

test('reachedIndex is the last point whose time is not after the clock', () => {
  const points = lyonPoints();
  assert.equal(model.reachedIndex(points, 0), 0);
  assert.equal(model.reachedIndex(points, 9.99), 0);
  assert.equal(model.reachedIndex(points, 10), 1);
  assert.equal(model.reachedIndex(points, 100), 4);
});

test('markerPosition glides in a straight line between two points', () => {
  const points = lyonPoints();
  const halfway = model.markerPosition(points, 5);
  assert.ok(Math.abs(halfway.lat - 45.805) < 1e-9);
  assert.ok(Math.abs(halfway.lon - 4.765) < 1e-9);
  assert.deepEqual(model.markerPosition(points, 40), { lat: 45.75, lon: 4.85 });
});

test('markerPosition does not divide by zero on two points at the same time', () => {
  const points = [point({ t: 0 }), point({ t: 0, lat: 46, lon: 5 }), point({ t: 1, lat: 47, lon: 6 })];
  const position = model.markerPosition(points, 0);
  assert.ok(Number.isFinite(position.lat) && Number.isFinite(position.lon));
});

test('advance moves the clock by the speed and the HUD only shows reached points', () => {
  const points = lyonPoints();
  let state = { ...model.initialState(), playing: true, speed: 5 };
  state = model.advance(state, points, 3);
  assert.equal(state.clock, 15);
  assert.equal(state.reached, 1);
  assert.equal(model.hudView(points[state.reached]).badge.text, 'Hors ZFE');
});

test('advance does nothing while paused', () => {
  const state = model.advance(model.initialState(), lyonPoints(), 3);
  assert.equal(state.clock, 0);
});

test('the end of the trip pauses on the last point', () => {
  const points = lyonPoints();
  const state = model.advance({ ...model.initialState(), playing: true, speed: 20 }, points, 10);
  assert.equal(state.clock, 40);
  assert.equal(state.reached, 4);
  assert.equal(state.playing, false);
  assert.equal(state.ended, true);
});

// --- T021: journal (FR-013) ------------------------------------------------

test('the journal adds a line at each state or level change, at the point time', () => {
  const points = lyonPoints();
  const state = model.advance({ ...model.initialState(), playing: true }, points, 30);
  assert.deepEqual(state.journal, [
    '08:00:20 — Approche de la ZFE',
    '08:00:20 — Niveau d’alerte 2',
    '08:00:30 — Dans la ZFE',
    '08:00:30 — Niveau d’alerte 3',
  ]);
});

test('the journal adds a line for a placed harsh braking', () => {
  const points = [point(), point({ rank: 2, t: 10, time: '2026-12-26T12:00:10+01:00', harshBraking: true })];
  const state = model.advance({ ...model.initialState(), playing: true }, points, 10);
  assert.ok(state.journal.includes('12:00:10 — Freinage violent'));
});

test('the journal ends with a summary line that counts unplaced brakings', () => {
  const replay = {
    points: lyonPoints(),
    summary: { pointCount: 5, durationSeconds: 40, harshBrakingCount: 1, unplacedBrakingCount: 1 },
  };
  const state = model.advance({ ...model.initialState(), playing: true, speed: 20 }, replay.points, 10, replay.summary);
  assert.equal(state.journal.at(-1), 'Fin du trajet : 5 points, 40 s, 1 freinage violent (1 sans position sur la carte)');
});

// --- T031: keyboard (FR-014) -----------------------------------------------

test('Space toggles playing and pause', () => {
  const playing = model.applyKey(model.initialState(), ' ');
  assert.equal(playing.playing, true);
  assert.equal(model.applyKey(playing, ' ').playing, false);
});

test('1, 2 and 3 set the speed to x1, x5 and x20', () => {
  const state = model.initialState();
  assert.equal(model.applyKey(state, '3').speed, 20);
  assert.equal(model.applyKey(state, '2').speed, 5);
  assert.equal(model.applyKey(model.applyKey(state, '3'), '1').speed, 1);
});

test('R goes back to the first point, paused, with an empty journal, keeping the speed', () => {
  const points = lyonPoints();
  const played = model.advance({ ...model.initialState(), playing: true, speed: 20 }, points, 10, { pointCount: 5, durationSeconds: 40, harshBrakingCount: 0, unplacedBrakingCount: 0 });
  for (const key of ['r', 'R']) {
    const reset = model.applyKey(played, key);
    assert.deepEqual(reset, { ...model.initialState(), speed: 20 });
  }
});

test('Space does nothing at the end of the trip: R restarts it', () => {
  const ended = { ...model.initialState(), clock: 40, reached: 4, ended: true };
  assert.equal(model.applyKey(ended, ' ').playing, false);
});

test('any other key leaves the state unchanged', () => {
  const state = { ...model.initialState(), playing: true, speed: 5 };
  for (const key of ['a', 'Enter', 'ArrowLeft', '4', 'Escape']) {
    assert.equal(model.applyKey(state, key), state);
  }
});

test('isHandledKey tells which keys the page takes over', () => {
  assert.deepEqual([' ', '1', '2', '3', 'r', 'R', 'a'].map(model.isHandledKey), [true, true, true, true, true, true, false]);
});

// --- T050: trace dots (D8) -------------------------------------------------

const at = (clock, reached) => ({ ...model.initialState(), clock, reached });

test('a dot is grey until its point is reached', () => {
  const points = lyonPoints();
  assert.deepEqual([0, 1, 2, 3, 4].map((index) => model.pointTone(points, index, at(12, 1))),
    ['green', 'green', 'grey', 'grey', 'grey']);
});

test('a reached dot takes the badge colour of its own level and keeps it', () => {
  const points = lyonPoints();
  assert.deepEqual([0, 1, 2, 3, 4].map((index) => model.pointTone(points, index, at(40, 4))),
    ['green', 'green', 'orange', 'red', 'red']);
  const level1 = [point(), point({ t: 10, alertLevel: 1 })];
  assert.equal(model.pointTone(level1, 1, at(10, 1)), 'orange');
});

test('at load and after R every dot is grey, the first one included', () => {
  const points = lyonPoints();
  const reset = model.applyKey({ ...at(40, 4), ended: true }, 'R');
  for (const state of [model.initialState(), reset]) {
    assert.deepEqual(points.map((_, index) => model.pointTone(points, index, state)),
      ['grey', 'grey', 'grey', 'grey', 'grey']);
  }
});

test('the first dot turns green as soon as the replay starts', () => {
  const points = lyonPoints();
  const playing = model.advance({ ...model.initialState(), playing: true }, points, 0.1);
  assert.equal(model.pointTone(points, 0, playing), 'green');
});

// --- T037: braking marks (FR-012) ------------------------------------------

const brakingPoints = () => [
  point({ rank: 1, t: 0, time: '2026-12-20T10:00:00+00:00', harshBraking: true }),
  point({ rank: 2, t: 10, time: '2026-12-20T10:00:10+00:00' }),
  point({ rank: 3, t: 20, time: '2026-12-20T10:00:20+00:00', harshBraking: true }),
  point({ rank: 4, t: 30, time: '2026-12-20T10:00:30+00:00' }),
];

test('brakingMarks gives one mark per reached point with a harsh braking', () => {
  const points = brakingPoints();
  assert.deepEqual(model.brakingMarks(points, at(15, 1)), [0]);
  assert.deepEqual(model.brakingMarks(points, at(30, 3)), [0, 2]);
});

test('brakingMarks is empty at load and after R', () => {
  const points = brakingPoints();
  assert.deepEqual(model.brakingMarks(points, model.initialState()), []);
  assert.deepEqual(model.brakingMarks(points, model.applyKey(at(30, 3), 'R')), []);
});

test('a braking without a point leaves no mark', () => {
  const points = lyonPoints();
  assert.deepEqual(model.brakingMarks(points, at(40, 4)), []);
});

test('a braking on the first point is written to the journal when the replay starts', () => {
  const state = model.advance({ ...model.initialState(), playing: true }, brakingPoints(), 1);
  assert.deepEqual(state.journal, ['10:00:00 — Freinage violent']);
});

// --- T052: replay choice for GitHub Pages (FR-020) -------------------------

test('?replay=lyon and ?replay=lille-fictif load the published demo replays', () => {
  assert.deepEqual(model.replaySources('?replay=lyon'), { urls: ['replays/lyon.json'] });
  assert.deepEqual(model.replaySources('?replay=lille-fictif'), { urls: ['replays/lille-fictif.json'] });
  assert.deepEqual(model.replaySources('?x=1&replay=lyon'), { urls: ['replays/lyon.json'] });
  assert.deepEqual(model.replaySources('?replay=lyon-1hz'), { urls: ['replays/lyon-1hz.json'] });
  assert.deepEqual(model.replaySources('?replay=lyon-reel'), { urls: ['replays/lyon-reel.json'] });
});

test('without the parameter the page tries the local replay.json, then Lyon', () => {
  assert.deepEqual(model.replaySources(''), { urls: ['replay.json', 'replays/lyon.json'] });
  assert.deepEqual(model.replaySources('?replay='), { urls: ['replay.json', 'replays/lyon.json'] });
});

test('an unknown replay name gives a message listing the allowed values', () => {
  assert.deepEqual(model.replaySources('?replay=douai'), {
    error: {
      text: 'Rejeu inconnu : « douai » (valeurs admises : lyon, lyon-1hz, lyon-reel, lille-fictif).',
      command: null,
    },
  });
});
