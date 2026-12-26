// Checks a replay file written by the exporter with the page's own validation (used by the CI):
//   node viewer/tests/validate-file.mjs <replay.json>...
import { readFileSync } from 'node:fs';
import { validateReplay } from '../js/replay-model.js';

let failed = false;
for (const path of process.argv.slice(2)) {
  const { error } = validateReplay(readFileSync(path, 'utf8'));
  console.log(error ? `${path} : ${error.text}` : `${path} : valide`);
  failed ||= Boolean(error);
}
process.exit(failed ? 1 : 0);
