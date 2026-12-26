// Static checks of the page files: no browser is available in the container or the CI, so these tests
// read index.html, page.css and app.js and check the rules that keep the map visible on a valid replay.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';

const read = (path) => readFileSync(new URL(`../${path}`, import.meta.url), 'utf8');
const html = read('index.html');
const css = read('css/page.css').replace(/\/\*[\s\S]*?\*\//g, '');
const app = read('js/app.js');

test('#message and #banner start hidden in index.html', () => {
  assert.match(html, /<div class="message" id="message" hidden>/);
  assert.match(html, /<p class="banner" id="banner" hidden>/);
});

test('page.css makes the hidden attribute win over display: flex', () => {
  assert.match(css, /\[hidden\]\s*\{\s*display:\s*none\s*!important;?\s*\}/);
});

test('app.js shows #message only from showMessage, which runs only when loading fails', () => {
  const unhide = [...app.matchAll(/\.hidden\s*=\s*false/g)].length;
  assert.equal(unhide, 2, 'one for the message, one for the tile banner');
  const showMessage = app.slice(app.indexOf('function showMessage'), app.indexOf('function renderHud'));
  assert.match(showMessage, /box\.hidden = false/);
  const start = app.slice(app.indexOf('async function start'));
  assert.equal([...start.matchAll(/showMessage\(/g)].length, 1);
  assert.match(start, /if \(error\) \{\s*showMessage\(error\);\s*return;/);
});

test('app.js writes no error text: every message comes from replay-model.js (T046)', () => {
  for (const text of ['Fichier de rejeu', 'Fond de carte', 'introuvable', 'inaccessible', 'illisible', 'dotnet run']) {
    assert.ok(!app.includes(text), text);
  }
  assert.match(app, /model\.loadErrorMessage\(/);
  assert.match(app, /model\.validateReplay\(/);
  assert.match(app, /model\.tileErrorBanner\(\)/);
});

test('braking marks are dark rings of 9 px drawn from brakingMarks, removed when R clears them (D9)', () => {
  assert.match(app, /BRAKING_RING = \{ radius: 9, weight: 2, color: '#16352a', fill: false, interactive: false \}/);
  assert.match(app, /syncBrakingRings\(map, rings, replay\.points, model\.brakingMarks\(replay\.points, state\)\)/);
  assert.match(app, /ring\.remove\(\)/);
});

test('every path of the page is relative, so it works under the GitHub Pages folder (FR-020)', () => {
  for (const [, path] of html.matchAll(/(?:href|src)="([^"]+)"/g)) {
    assert.ok(!path.startsWith('/') && !/^[a-z]+:/i.test(path), path);
  }
  assert.ok(!/fetch\(\s*['"`]\//.test(app), 'fetch with an absolute path');
  assert.match(app, /model\.replaySources\(window\.location\.search\)/);
});
