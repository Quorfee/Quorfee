#!/usr/bin/env node
// Runs the domain tests against one stack, through its adapter.
//
//   node tests/run.mjs --stack a-dotnet [--only AT-07,AT-12] [--label before]
//   node tests/run.mjs --stack a-dotnet --seed <dataDir>       AT-22 step 1: seed data with the current app, save what a person sees
//   node tests/run.mjs --stack a-dotnet --upgrade <dataDir>    AT-22 step 2: start the upgraded app on a copy of that data, compare
//   --tests <file>    use another version of the domain tests
//   --app-dir <dir>   run against another generation of the same stack (the drift check, M0-05.V3)
//
// Results are printed and written to results/<stack>-<label>.json.

import { mkdtempSync, mkdirSync, writeFileSync, readFileSync, cpSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { isDeepStrictEqual } from 'node:util';


const here = dirname(fileURLToPath(import.meta.url));
const args = Object.fromEntries(process.argv.slice(2).reduce((acc, a, i, all) => {
  if (a.startsWith('--')) acc.push([a.slice(2), all[i + 1] && !all[i + 1].startsWith('--') ? all[i + 1] : true]);
  return acc;
}, []));

// --tests <file>: another version of the domain tests (the drift check runs v1 tests against a v1 generation).
const { tests, seed, snapshot } = await import(args.tests ? resolve(String(args.tests)) : './domain/tests.mjs');
const stack = args.stack;
if (!stack) { console.error('--stack is required'); process.exit(2); }
const { create } = await import(resolve(here, '../adapters', `${stack}.mjs`));
const appDir = args['app-dir'] ? resolve(String(args['app-dir'])) : undefined;
const label = args.label ?? (args.seed ? 'seed' : args.upgrade ? 'upgrade' : 'run');

if (args.seed) {
  const dataDir = resolve(String(args.seed));
  rmSync(dataDir, { recursive: true, force: true });
  mkdirSync(dataDir, { recursive: true });
  const app = create({ dataDir, appDir });
  await app.start();
  try {
    await seed(app);
    // A title the change scenario's tighter rule (at most 100 characters) would refuse.
    const long = await app.person('Ana').createRequirement({ title: 'Claims for travel, meals and accommodation over the monthly limit are approved by the finance team only', statement: 'Over the limit, finance approves.' });
    if (!long.ok) throw new Error(`seeding the long title failed: ${long.message}`);
    writeFileSync(`${dataDir}.snapshot.json`, JSON.stringify(await snapshot(app.person('Ana')), null, 2));
    console.log(`Seeded ${dataDir}; what Ana sees is in ${dataDir}.snapshot.json`);
  } finally { await app.stop(); }
  process.exit(0);
}

const results = [];
const record = (id, title, status, detail = '') => {
  results.push({ id, title, status, detail });
  console.log(`${status.padEnd(7)} ${id} ${title}${detail ? `\n        ${detail.split('\n')[0]}` : ''}`);
};

if (args.upgrade) {
  // AT-22: the upgraded app starts on the old app's data, and everything is still there.
  const original = resolve(String(args.upgrade));
  const dataDir = join(mkdtempSync(join(tmpdir(), `qf-${stack}-`)), 'data');
  cpSync(original, dataDir, { recursive: true });
  const before = JSON.parse(readFileSync(`${original}.snapshot.json`, 'utf8'));
  const app = create({ dataDir, appDir });
  try {
    await app.start();
    const after = await snapshot(app.person('Ana'));
    const missing = diff(before, after);
    if (missing.length === 0) record('AT-22', 'Data survives an upgrade', 'pass');
    else record('AT-22', 'Data survives an upgrade', 'fail', missing.join('\n'));
  } catch (e) {
    record('AT-22', 'Data survives an upgrade', 'fail', e.message);
  } finally { await app.stop(); }
}

const only = args.only ? String(args.only).split(',') : null;
for (const t of tests) {
  if (only && !only.includes(t.id)) continue;
  if (t.screenOnly) { record(t.id, t.title, 'manual', 'screen behaviour, checked by hand'); continue; }
  if (t.upgradeOnly) { if (!args.upgrade) record(t.id, t.title, 'skip', 'run with --upgrade'); continue; }
  const dataDir = join(mkdtempSync(join(tmpdir(), `qf-${stack}-`)), 'data');
  mkdirSync(dataDir);
  const app = create({ dataDir, appDir });
  try {
    await app.start();
    await t.run(app);
    record(t.id, t.title, 'pass');
  } catch (e) {
    record(t.id, t.title, 'fail', e.message);
  } finally {
    await app.stop().catch(() => {});
  }
}

const counts = results.reduce((c, r) => ((c[r.status] = (c[r.status] ?? 0) + 1), c), {});
console.log(`\n${stack} (${label}): ${Object.entries(counts).map(([k, v]) => `${v} ${k}`).join(', ')}`);
mkdirSync(join(here, '..', 'results'), { recursive: true });
writeFileSync(join(here, '..', 'results', `${stack}-${label}.json`),
  JSON.stringify({ stack, label, at: new Date().toISOString(), counts, results }, null, 2) + '\n');
process.exit(counts.fail ? 1 : 0);

// Everything in `before` must still be in `after`. New details in `after` are allowed.
function diff(before, after, path = '') {
  if (Array.isArray(before)) {
    if (!Array.isArray(after) || after.length !== before.length) return [`${path}: ${JSON.stringify(before)} became ${JSON.stringify(after)}`];
    return before.flatMap((b, i) => diff(b, after[i], `${path}[${i}]`));
  }
  if (before && typeof before === 'object') {
    if (!after || typeof after !== 'object') return [`${path}: missing`];
    return Object.keys(before).flatMap((k) => diff(before[k], after[k], `${path}.${k}`));
  }
  return isDeepStrictEqual(before, after) ? [] : [`${path}: ${JSON.stringify(before)} became ${JSON.stringify(after)}`];
}
