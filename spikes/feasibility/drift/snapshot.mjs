#!/usr/bin/env node
// Structural snapshot of one generation of app A, for the drift check (M0-05.V3).
// Starts the app on fresh data, seeds the AT-21 data, gives a name on the start
// screen, then visits every screen reachable by links (and REQ-1) and records
// what a person sees as an accessibility tree: structure and wording, not pixels.
//
//   node drift/snapshot.mjs <appDir> <out.json>
//
// Needs Playwright (preinstalled in the spike's environment).

import { mkdtempSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { createRequire } from 'node:module';
import { create } from '../adapters/a-dotnet.mjs';
import { seed } from '../tests/domain/tests.mjs';

const require = createRequire(import.meta.url);
const { chromium } = require('playwright');
const [appDir, out] = process.argv.slice(2);
const base = 'http://localhost:5100';

const dataDir = join(mkdtempSync(join(tmpdir(), 'qf-drift-')), 'data');
const app = create({ dataDir, appDir: resolve(appDir) });
await app.start();
const browser = await chromium.launch();
const pages = {};
try {
  await seed(app);
  const page = await browser.newPage();
  await page.goto(base + '/');
  await page.waitForTimeout(1500);
  pages['(start)'] = await page.locator('body').ariaSnapshot();
  await page.getByRole('textbox').first().fill('Ana');
  await page.getByRole('button').first().click();
  await page.waitForTimeout(1500);

  const queue = [new URL(page.url()).pathname], seen = new Set();
  while (queue.length && seen.size < 30) {
    const path = queue.shift();
    if (seen.has(path)) continue;
    seen.add(path);
    await page.goto(base + path);
    await page.waitForTimeout(1200);
    pages[path] = await page.locator('body').ariaSnapshot();
    const hrefs = await page.locator('a[href]').evaluateAll((as) => as.map((a) => a.href));
    for (const h of hrefs) {
      const u = new URL(h);
      if (u.origin === base && !seen.has(u.pathname) && !u.pathname.startsWith('/api') && !u.pathname.startsWith('/_')) queue.push(u.pathname);
    }
  }
} finally {
  await browser.close();
  await app.stop();
}
writeFileSync(out, JSON.stringify(pages, null, 2) + '\n');
console.log(`${Object.keys(pages).length} screens -> ${out}`);
