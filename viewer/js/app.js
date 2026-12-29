// Display of the replay page: DOM and Leaflet only. Every value comes from replay.json (principle II);
// the logic that can be tested lives in replay-model.js.
import * as model from './replay-model.js';

const TILES = 'https://tile.openstreetmap.org/{z}/{x}/{y}.png';
const ATTRIBUTION = '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors';
const ICONS = {
  green: '<svg viewBox="0 0 20 20"><circle cx="10" cy="10" r="8" fill="none" stroke="currentColor" stroke-width="2.5"/><path d="M6 10.5l3 3 5-6" fill="none" stroke="currentColor" stroke-width="2.5"/></svg>',
  orange: '<svg viewBox="0 0 20 20"><path d="M10 2l9 16H1z" fill="none" stroke="currentColor" stroke-width="2.2"/><path d="M10 8v4M10 14v1.5" stroke="currentColor" stroke-width="2.2"/></svg>',
  red: '<svg viewBox="0 0 20 20"><circle cx="10" cy="10" r="8" fill="none" stroke="currentColor" stroke-width="2.5"/><path d="M5.5 10h9" stroke="currentColor" stroke-width="3"/></svg>',
};
const TRUCK = '<svg viewBox="0 0 32 24" width="32" height="24"><rect x="1" y="4" width="19" height="13" rx="2" fill="#16352a"/><path d="M20 8h6l5 5v4H20z" fill="#1f7a4d"/><circle cx="8" cy="19" r="3" fill="#16352a" stroke="#fff" stroke-width="1.5"/><circle cx="25" cy="19" r="3" fill="#16352a" stroke="#fff" stroke-width="1.5"/></svg>';

// D8: grey trace and dots; a reached dot takes the badge colour of its level (hud.css values).
const DOT_COLOURS = { grey: '#6f6f6f', green: '#2ecc71', orange: '#f28c28', red: '#e74c3c' };
// D9: a harsh braking mark is a dark ring (charter ink) around the dot of its point, cleared by R.
const BRAKING_RING = { radius: 9, weight: 2, color: '#16352a', fill: false, interactive: false };

const element = (id) => document.getElementById(id);

// Shows a message of replay-model.js (text and regeneration command) in place of the map (FR-017).
function showMessage(error) {
  const box = element('message');
  box.replaceChildren();
  const title = document.createElement('p');
  title.textContent = error.text;
  box.append(title);
  if (error.command) {
    const command = document.createElement('code');
    command.textContent = error.command;
    box.append(command);
  }
  box.hidden = false;
}

function renderHud(point) {
  const view = model.hudView(point);
  element('speed').textContent = view.speed;
  element('badge').className = `badge ${view.badge.tone}`;
  element('badge-icon').innerHTML = ICONS[view.badge.tone];
  element('badge-text').textContent = view.badge.text;
  element('centre').className = `centre ${view.centre.tone}`;
  element('centre-title').textContent = view.centre.title;
  element('centre-subtitle').textContent = view.centre.subtitle;
  element('mention-top').textContent = view.mentionTop;
  element('mention-bottom').textContent = view.mentionBottom;
}

function renderJournal(lines) {
  element('journal').replaceChildren(...lines.map((line) => {
    const item = document.createElement('li');
    item.textContent = line;
    return item;
  }));
}

function renderPlayback(state) {
  const status = state.ended ? 'fin du trajet' : state.playing ? 'lecture' : 'en pause';
  element('playback').textContent = `x${state.speed} · ${status}`;
}

function createMap(replay) {
  const map = L.map('map', {
    zoomControl: false,
    attributionControl: false,
    scrollWheelZoom: false,
    dragging: true, // after a zoom with the buttons, the mouse moves the map (FR-008b)
    doubleClickZoom: false,
    boxZoom: false,
    keyboard: false,
    touchZoom: false,
  });
  // Attribution and zoom buttons at the top right: the bottom right corner stays empty (FR-015).
  L.control.attribution({ position: 'topright', prefix: false }).addTo(map);
  L.control.zoom({ position: 'topright' }).addTo(map);
  const tiles = L.tileLayer(TILES, { maxZoom: 19, attribution: ATTRIBUTION }).addTo(map);
  tiles.on('tileerror', () => {
    const banner = element('banner');
    banner.textContent = model.tileErrorBanner();
    banner.hidden = false;
  });

  L.polygon(replay.zone.vertices, { color: '#16352a', weight: 2, fillColor: '#1f7a4d', fillOpacity: 0.12 }).addTo(map);

  // Framing on the zone and the whole trip (FR-008), kept out of the webcam corner (FR-015).
  const bounds = L.latLngBounds([...replay.zone.vertices, ...replay.points.map((p) => [p.lat, p.lon])]);
  const size = map.getSize();
  map.fitBounds(bounds, {
    paddingTopLeft: [40, 40],
    paddingBottomRight: [Math.round(size.x * 0.25) + 40, Math.round(size.y * 0.3) + 40],
  });
  return map;
}

// D8: the whole trace in a thin dotted grey line, one small dot per GPS point (decisions are taken there).
function drawTrace(map, points) {
  const latLngs = points.map((p) => [p.lat, p.lon]);
  L.polyline(latLngs, { color: DOT_COLOURS.grey, weight: 2, dashArray: '2 6', interactive: false }).addTo(map);
  return latLngs.map((latLng) => L.circleMarker(latLng, {
    radius: 4, weight: 1, color: DOT_COLOURS.grey, fillColor: DOT_COLOURS.grey, fillOpacity: 1, interactive: false,
  }).addTo(map));
}

// D9: keeps one ring per marked point; adds the new ones, removes those R cleared.
function syncBrakingRings(map, rings, points, marks) {
  const wanted = new Set(marks);
  for (const [index, ring] of rings) {
    if (!wanted.has(index)) {
      ring.remove();
      rings.delete(index);
    }
  }
  for (const index of wanted) {
    if (!rings.has(index)) {
      rings.set(index, L.circleMarker([points[index].lat, points[index].lon], BRAKING_RING).addTo(map));
    }
  }
}

// Fetches and checks the replay chosen by ?replay= (FR-020); tries the next source only on a 404.
// Returns { replay } or { error } with a message of replay-model.js.
async function loadReplay() {
  const { urls, error } = model.replaySources(window.location.search);
  if (error) {
    return { error };
  }
  for (const [index, url] of urls.entries()) {
    let response;
    try {
      response = await fetch(url, { cache: 'no-store' });
    } catch {
      return { error: model.loadErrorMessage(null) };
    }
    if (response.ok) {
      return model.validateReplay(await response.text());
    }
    if (response.status !== 404 || index === urls.length - 1) {
      return { error: model.loadErrorMessage(response.status) };
    }
  }
  return { error: model.loadErrorMessage(404) };
}

async function start() {
  const { replay, error } = await loadReplay();
  if (error) {
    showMessage(error);
    return;
  }

  const map = createMap(replay);
  const dots = drawTrace(map, replay.points);
  const rings = new Map();
  const first = replay.points[0];
  const marker = L.marker([first.lat, first.lon], {
    icon: L.divIcon({ className: 'truck', html: TRUCK, iconSize: [32, 24], iconAnchor: [16, 12] }),
    keyboard: false,
  }).addTo(map);

  let state = model.initialState();
  let shownReached = -1;
  let shownJournal = -1;
  let shownDots = null;
  const render = () => {
    const dotsKey = `${state.reached}:${state.clock > 0}`;
    if (dotsKey !== shownDots) {
      dots.forEach((dot, index) => {
        const colour = DOT_COLOURS[model.pointTone(replay.points, index, state)];
        if (dot.options.fillColor !== colour) {
          dot.setStyle({ color: colour, fillColor: colour });
        }
      });
      syncBrakingRings(map, rings, replay.points, model.brakingMarks(replay.points, state));
      shownDots = dotsKey;
    }
    const position = model.markerPosition(replay.points, state.clock);
    marker.setLatLng([position.lat, position.lon]);
    if (state.reached !== shownReached) {
      renderHud(replay.points[state.reached]);
      shownReached = state.reached;
    }
    if (state.journal.length !== shownJournal) {
      renderJournal(state.journal);
      shownJournal = state.journal.length;
    }
    renderPlayback(state);
  };

  let last = performance.now();
  const frame = (now) => {
    state = model.advance(state, replay.points, (now - last) / 1000, replay.summary);
    last = now;
    render();
    requestAnimationFrame(frame);
  };

  // Keyboard only (FR-014): Space, 1, 2, 3, R; Space must not scroll the page.
  document.addEventListener('keydown', (event) => {
    if (event.ctrlKey || event.metaKey || event.altKey || !model.isHandledKey(event.key)) {
      return;
    }
    event.preventDefault();
    state = model.applyKey(state, event.key);
    last = performance.now();
    render();
  });
  render();
  requestAnimationFrame(frame);
}

start();
