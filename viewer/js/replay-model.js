// Pure logic of the replay page: no DOM, no Leaflet, so that `node --test` can check it
// (specs/001-visionneuse-replay/research.md R6). The page only displays what replay.json says
// (constitution, principle II).

/** Only replay file format this page can read (contracts/replay-format.md). */
export const FORMAT_VERSION = 1;
