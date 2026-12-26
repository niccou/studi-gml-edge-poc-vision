import { test } from 'node:test';
import assert from 'node:assert/strict';
import * as model from '../js/replay-model.js';

test('the module reads format version 1', () => {
  assert.equal(model.FORMAT_VERSION, 1);
});
