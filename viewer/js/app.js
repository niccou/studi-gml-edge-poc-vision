// Display of the replay page: DOM and Leaflet only. Every value comes from replay.json (principle II);
// the logic that can be tested lives in replay-model.js.
import * as model from './replay-model.js';

const REGENERATE = 'dotnet run --project src/GmlEdge.Replay -- --zone <zone.json> --gps <trace.json>';
const TILES = 'https://tile.openstreetmap.org/{z}/{x}/{y}.png';
const ATTRIBUTION = '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors';
const ICONS = {
  green: '<svg viewBox="0 0 20 20"><circle cx="10" cy="10" r="8" fill="none" stroke="currentColor" stroke-width="2.5"/><path d="M6 10.5l3 3 5-6" fill="none" stroke="currentColor" stroke-width="2.5"/></svg>',
  orange: '<svg viewBox="0 0 20 20"><path d="M10 2l9 16H1z" fill="none" stroke="currentColor" stroke-width="2.2"/><path d="M10 8v4M10 14v1.5" stroke="currentColor" stroke-width="2.2"/></svg>',
  red: '<svg viewBox="0 0 20 20"><circle cx="10" cy="10" r="8" fill="none" stroke="currentColor" stroke-width="2.5"/><path d="M5.5 10h9" stroke="currentColor" stroke-width="3"/></svg>',
};
const TRUCK = '<svg viewBox="0 0 32 24" width="32" height="24"><rect x="1" y="4" width="19" height="13" rx="2" fill="#16352a"/><path d="M20 8h6l5 5v4H20z" fill="#1f7a4d"/><circle cx="8" cy="19" r="3" fill="#16352a" stroke="#fff" stroke-width="1.5"/><circle cx="25" cy="19" r="3" fill="#16352a" stroke="#fff" stroke-width="1.5"/></svg>';

const element = (id) => document.getElementById(id);

function showMessage(text) {
  const box = element('message');
  box.replaceChildren();
  const title = document.createElement('p');
  title.textContent = text;
  const command = document.createElement('code');
  command.textContent = REGENERATE;
  box.append(title, command);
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
    dragging: false,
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
    banner.textContent = 'Fond de carte indisponible';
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

async function loadReplay() {
  const response = await fetch('/replay.json', { cache: 'no-store' });
  if (!response.ok) {
    throw new Error(response.status === 404 ? 'Fichier de rejeu introuvable.' : `Fichier de rejeu inaccessible : HTTP ${response.status}.`);
  }
  return response.json();
}

async function start() {
  let replay;
  try {
    replay = await loadReplay();
  } catch (error) {
    showMessage(error instanceof SyntaxError ? `Fichier de rejeu illisible : ${error.message}.` : error.message);
    return;
  }

  const map = createMap(replay);
  const first = replay.points[0];
  const marker = L.marker([first.lat, first.lon], {
    icon: L.divIcon({ className: 'truck', html: TRUCK, iconSize: [32, 24], iconAnchor: [16, 12] }),
    keyboard: false,
  }).addTo(map);

  let state = model.initialState();
  let shownReached = -1;
  let shownJournal = -1;
  const render = () => {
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
