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

// HUD readability on video (FR-016b): the mentions are #a0a0a0 (contrast >= 7:1 on the #121417 screen)
// and at least 1rem, yet smaller and paler than the speed and the badge.
const hud = read('css/hud.css').replace(/\/\*[\s\S]*?\*\//g, '');
const rule = (selector) => {
  const found = hud.match(new RegExp(`(?:^|\\})\\s*${selector.replace('.', '\\.')}\\s*\\{([^}]*)\\}`));
  assert.ok(found, `rule ${selector} in hud.css`);
  return found[1];
};
const property = (body, name) => body.match(new RegExp(`(?:^|;)\\s*${name}:\\s*([^;]+)`))?.[1].trim();
const rem = (value) => Number(value.match(/^([\d.]+)rem$/)[1]);
const luminance = (hex) => {
  const [r, g, b] = [1, 3, 5].map((i) => parseInt(hex.slice(i, i + 2), 16) / 255)
    .map((c) => (c <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4));
  return 0.2126 * r + 0.7152 * g + 0.0722 * b;
};
const contrast = (a, b) => {
  const [hi, lo] = [luminance(a), luminance(b)].sort((x, y) => y - x);
  return (hi + 0.05) / (lo + 0.05);
};

test('HUD mentions are #a0a0a0, contrast at least 7:1 on the screen, and at least 1rem', () => {
  const mention = rule('.mention');
  const screen = property(rule('.screen'), 'background');
  assert.equal(screen, '#121417');
  assert.equal(property(mention, 'color'), '#a0a0a0');
  assert.ok(contrast('#a0a0a0', screen) >= 7);
  assert.ok(rem(property(mention, 'font-size')) >= 1);
});

test('HUD mentions stay smaller and paler than the speed and the badge', () => {
  const mention = rule('.mention');
  const speed = rule('.speed');
  const badge = rule('.badge');
  assert.ok(rem(property(mention, 'font-size')) < rem(property(speed, 'font-size')));
  assert.ok(rem(property(mention, 'font-size')) < rem(property(badge, 'font-size')));
  assert.ok(luminance(property(mention, 'color')) < luminance(property(speed, 'color')));
});

test('no HUD text is under 1rem (the « km/h » unit is part of the speed text)', () => {
  assert.match(html, /<p class="speed" id="speed">— km\/h<\/p>/);
  for (const [, value] of hud.matchAll(/font-size:\s*([^;}]+)/g)) {
    assert.ok(rem(value.trim()) >= 1, `font-size ${value} in hud.css`);
  }
});
