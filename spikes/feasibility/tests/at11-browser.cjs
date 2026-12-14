// AT-11 by browser, for the M0-05 spike (see FINDINGS.md). Throwaway, like the rest of the spike.
// node tests/at11-browser.cjs <a-dotnet|b-typescript> <http://localhost:5100/|http://localhost:5200/>
const { chromium } = require('playwright');
(async () => {
  const [stack, url] = process.argv.slice(2);
  const { create } = await import(require('path').join(__dirname, '..', 'adapters', `${stack}.mjs`));
  const fs = require('fs'); const dir = fs.mkdtempSync('' + require('os').tmpdir() + '/qf-at11-'); fs.mkdirSync(dir+'/data');
  const app = create({ dataDir: dir+'/data' }); await app.start();
  const b = await chromium.launch(); const p = await b.newPage();
  try {
    await p.goto(url); await p.getByRole('textbox').first().fill('Ana'); await p.getByRole('button', { name: /start/i }).click();
    await p.waitForTimeout(1500);
    await p.getByRole('link', { name: /new requirement/i }).or(p.getByRole('button', { name: /new requirement/i })).first().click();
    await p.waitForTimeout(1500);
    await p.getByLabel(/statement/i).fill('Claims over 500 need a second approver before payment.');
    await p.getByRole('button', { name: /^(save|create)/i }).click();
    await p.waitForTimeout(1500);
    console.log(await p.locator("main").ariaSnapshot());
    console.log('STATEMENT VALUE:', await p.getByLabel(/statement/i).inputValue());
  } finally { await b.close(); await app.stop(); }
})();
