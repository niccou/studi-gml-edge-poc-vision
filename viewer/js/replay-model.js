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
