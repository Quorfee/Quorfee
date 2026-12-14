#!/usr/bin/env node
// Compares two structural snapshots (see snapshot.mjs), screen by screen.
// Times are masked, since they differ on every run. Prints a unified diff per
// screen that differs, and a summary line.
//
//   node drift/compare.mjs <before.json> <after.json>

import { readFileSync, writeFileSync, mkdtempSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { spawnSync } from 'node:child_process';

const [a, b] = process.argv.slice(2).map((f) => JSON.parse(readFileSync(f, 'utf8')));
const mask = (s) => s
  .replace(/\d{4}-\d\d-\d\d[ T]\d\d:\d\d(:\d\d(\.\d+)?)?(Z| UTC)?/g, '<time>')
  .replace(/\d{1,2} \w{3} \d{4},? \d\d:\d\d/g, '<time>');
const dir = mkdtempSync(join(tmpdir(), 'qf-cmp-'));
const screens = [...new Set([...Object.keys(a), ...Object.keys(b)])];
let same = 0, differ = 0, onlyBefore = 0, onlyAfter = 0, changedLines = 0;
for (const s of screens) {
  if (!(s in b)) { onlyBefore++; console.log(`\n### ${s}: only before`); continue; }
  if (!(s in a)) { onlyAfter++; console.log(`\n### ${s}: only after`); continue; }
  const [x, y] = [mask(a[s]), mask(b[s])];
  if (x === y) { same++; continue; }
  differ++;
  writeFileSync(join(dir, 'before'), x + '\n');
  writeFileSync(join(dir, 'after'), y + '\n');
  const d = spawnSync('diff', ['-U1', join(dir, 'before'), join(dir, 'after')], { encoding: 'utf8' }).stdout;
  const body = d.split('\n').slice(2).join('\n');
  changedLines += body.split('\n').filter((l) => /^[-+]/.test(l)).length;
  console.log(`\n### ${s}\n${body}`);
}
console.log(`\nSummary: ${screens.length} screens; ${same} the same, ${differ} differ (${changedLines} changed lines), ${onlyBefore} only before, ${onlyAfter} only after.`);
