// T043: error messages of the page (FR-017, contracts/viewer-ui.md § Messages d'erreur, principe V).
import { test } from 'node:test';
import assert from 'node:assert/strict';
import * as model from '../js/replay-model.js';

const COMMAND = 'dotnet run --project src/GmlEdge.Replay -- --zone <zone.json> --gps <trace.json>';

const validPoint = (rank, t, overrides = {}) => ({
  rank, id: String(rank), time: `08:00:${String(t).padStart(2, '0')}`, t, lat: 45.8, lon: 4.8, speedKmh: null,
  zfeState: 'OUT', zoneEvent: 'NONE', distanceToEdgeMeters: 1000, alertLevel: 0, harshBraking: false, ...overrides,
});

const validReplay = () => ({
  formatVersion: 1,
  engine: { tag: 'v1.0-remise', commit: 'a726591b0908a7ac5ac5df2422807f796de58ab7' },
  parameters: {
    level1WarnDistanceMeters: 2000, level2WarnDistanceMeters: 500, brakingThresholdMps2: -2.5,
    smoothingWindowMs: 300, refractoryPeriodMs: 2000,
  },
  zone: { name: 'lyon_polygon', vertices: [[45.78, 4.8], [45.78, 4.86], [45.74, 4.86], [45.74, 4.8]], closedAutomatically: false },
  points: [validPoint(1, 0), validPoint(2, 10, { speedKmh: 50, harshBraking: true })],
  brakings: [{ timestamp: '2026-12-20T10:00:10Z', accelerationYMps2: -3.45, pointRank: 2 }, { timestamp: 'x', accelerationYMps2: -3, pointRank: null }],
  summary: {
    pointCount: 2, durationSeconds: 10, pointsByState: { OUT: 2, APPROACH: 0, IN: 0 },
    harshBrakingCount: 2, accelerometer: 'present', unplacedBrakingCount: 1,
  },
});

const check = (replay) => model.validateReplay(JSON.stringify(replay));

const invalid = (change) => {
  const replay = validReplay();
  change(replay);
  return check(replay).error;
};

test('a valid replay gives no message and the parsed file', () => {
  const result = check(validReplay());
  assert.equal(result.error, undefined);
  assert.equal(result.replay.points.length, 2);
});

test('unknown fields are ignored', () => {
  const result = check({ ...validReplay(), extra: true });
  assert.equal(result.error, undefined);
});

test('an empty file is unreadable', () => {
  assert.deepEqual(model.validateReplay('').error, { text: 'Fichier de rejeu illisible : fichier vide.', command: COMMAND });
  assert.equal(model.validateReplay('  \n').error.text, 'Fichier de rejeu illisible : fichier vide.');
});

test('invalid JSON is unreadable and names the parser problem', () => {
  const { error } = model.validateReplay('{ "formatVersion": 1,');
  assert.match(error.text, /^Fichier de rejeu illisible : .+\.$/);
  assert.equal(error.command, COMMAND);
});

test('a JSON value that is not an object is invalid', () => {
  assert.equal(model.validateReplay('[]').error.text, 'Fichier de rejeu invalide : le fichier n’est pas un objet JSON.');
});

test('formatVersion absent or other than 1', () => {
  assert.equal(invalid((r) => delete r.formatVersion).text, 'Fichier de rejeu invalide : formatVersion absent.');
  assert.equal(invalid((r) => { r.formatVersion = 2; }).text, 'Version de format inconnue : 2 (attendue : 1).');
  assert.equal(invalid((r) => { r.formatVersion = '1'; }).text, 'Version de format inconnue : "1" (attendue : 1).');
});

const REQUIRED = [
  'engine', 'engine.tag', 'engine.commit', 'parameters', 'parameters.level1WarnDistanceMeters',
  'parameters.level2WarnDistanceMeters', 'parameters.brakingThresholdMps2', 'parameters.smoothingWindowMs',
  'parameters.refractoryPeriodMs', 'zone', 'zone.name', 'zone.vertices', 'zone.closedAutomatically', 'points',
  'points[1].rank', 'points[1].id', 'points[1].time', 'points[1].t', 'points[1].lat', 'points[1].lon',
  'points[1].speedKmh', 'points[1].zfeState', 'points[1].zoneEvent', 'points[1].distanceToEdgeMeters',
  'points[1].alertLevel', 'points[1].harshBraking', 'brakings', 'brakings[0].timestamp',
  'brakings[0].accelerationYMps2', 'brakings[0].pointRank', 'summary', 'summary.pointCount',
  'summary.durationSeconds', 'summary.pointsByState', 'summary.pointsByState.OUT', 'summary.pointsByState.APPROACH',
  'summary.pointsByState.IN', 'summary.harshBrakingCount', 'summary.accelerometer', 'summary.unplacedBrakingCount',
];

const parent = (replay, path) => {
  const keys = path.replace(/\[(\d+)\]/g, '.$1').split('.');
  const last = keys.pop();
  return [keys.reduce((node, key) => node[key], replay), last];
};

test('each required field absent is named', () => {
  for (const path of REQUIRED) {
    const error = invalid((replay) => { const [node, key] = parent(replay, path); delete node[key]; });
    assert.equal(error.text, `Fichier de rejeu invalide : ${path} absent.`, path);
    assert.equal(error.command, COMMAND);
  }
});

test('each field of a wrong type is named with the expected type', () => {
  const cases = [
    ['engine.tag', 3, 'texte attendu'],
    ['parameters.level1WarnDistanceMeters', '2000', 'nombre attendu'],
    ['zone.vertices', {}, 'liste attendue'],
    ['zone.vertices[0]', [45.7], 'paire [lat, lon] attendue'],
    ['zone.closedAutomatically', 'non', 'booléen attendu'],
    ['points', {}, 'liste attendue'],
    ['points[0]', 'x', 'objet attendu'],
    ['points[1].rank', 2.5, 'entier attendu'],
    ['points[1].id', 2, 'texte ou null attendu'],
    ['points[1].lat', null, 'nombre attendu'],
    ['points[1].speedKmh', '50', 'nombre ou null attendu'],
    ['points[1].harshBraking', 1, 'booléen attendu'],
    ['brakings[0].pointRank', '2', 'entier ou null attendu'],
    ['summary.pointsByState', [], 'objet attendu'],
  ];
  for (const [path, value, expected] of cases) {
    const error = invalid((replay) => { const [node, key] = parent(replay, path); node[key] = value; });
    assert.equal(error.text, `Fichier de rejeu invalide : ${path} ${expected}.`, path);
  }
});

test('each field out of its values is named with the allowed values', () => {
  const cases = [
    ['points[1].zfeState', 'NEAR', 'hors de ses valeurs (OUT, APPROACH, IN)'],
    ['points[1].zoneEvent', 'LEAVE', 'hors de ses valeurs (NONE, APPROACH, ENTRY, EXIT)'],
    ['points[1].alertLevel', 4, 'hors de ses valeurs (0 à 3)'],
    ['points[1].distanceToEdgeMeters', -1, 'hors de ses valeurs (≥ 0)'],
    ['points[1].speedKmh', -5, 'hors de ses valeurs (≥ 0)'],
    ['points[1].lat', 91, 'hors de ses valeurs (−90 à 90)'],
    ['points[1].lon', 181, 'hors de ses valeurs (−180 à 180)'],
    ['summary.accelerometer', 'oui', 'hors de ses valeurs (present, absent)'],
    ['summary.unplacedBrakingCount', -1, 'hors de ses valeurs (≥ 0)'],
  ];
  for (const [path, value, expected] of cases) {
    const error = invalid((replay) => { const [node, key] = parent(replay, path); node[key] = value; });
    assert.equal(error.text, `Fichier de rejeu invalide : ${path} ${expected}.`, path);
  }
});

test('list and order rules of the contract', () => {
  assert.equal(invalid((r) => { r.zone.vertices.length = 2; }).text, 'Fichier de rejeu invalide : zone.vertices au moins 3 sommets attendus.');
  assert.equal(invalid((r) => { r.points.length = 1; }).text, 'Fichier de rejeu invalide : points au moins 2 points attendus.');
  assert.equal(invalid((r) => { r.points[0].t = 1; }).text, 'Fichier de rejeu invalide : points[0].t 0 attendu pour le premier point.');
  assert.equal(invalid((r) => { r.points[1].t = -1; }).text, 'Fichier de rejeu invalide : points[1].t heure qui recule.');
  assert.equal(invalid((r) => { r.parameters.level2WarnDistanceMeters = 3000; }).text,
    'Fichier de rejeu invalide : parameters.level2WarnDistanceMeters doit être inférieure à level1WarnDistanceMeters.');
});

test('loadErrorMessage names the HTTP or network problem and recalls the command', () => {
  assert.deepEqual(model.loadErrorMessage(404), { text: 'Fichier de rejeu introuvable.', command: COMMAND });
  assert.deepEqual(model.loadErrorMessage(500), { text: 'Fichier de rejeu inaccessible : réponse HTTP 500.', command: COMMAND });
  assert.deepEqual(model.loadErrorMessage(null), {
    text: 'Fichier de rejeu inaccessible : serveur injoignable (l’exporteur est-il lancé ?).', command: COMMAND,
  });
});

test('tileErrorBanner says the map background is unavailable', () => {
  assert.equal(model.tileErrorBanner(), 'Fond de carte indisponible');
});
