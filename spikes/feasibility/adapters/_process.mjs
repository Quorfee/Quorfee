// Starting and stopping an app for the test adapters. Shared by both adapters.

import { spawn } from 'node:child_process';
import { createWriteStream } from 'node:fs';

// Starts `command` in `cwd` with QF_SPIKE_DATA_DIR set, and waits until `url` answers.
export function startApp({ command, args, cwd, dataDir, url, log, timeoutMs = 120_000, env = {} }) {
  const out = log ? createWriteStream(log, { flags: 'a' }) : null;
  const child = spawn(command, args, {
    cwd,
    env: { ...process.env, QF_SPIKE_DATA_DIR: dataDir, ...env },
    stdio: ['ignore', 'pipe', 'pipe'],
    detached: true, // its own process group, so stop() takes any children with it
  });
  if (out) { child.stdout.pipe(out); child.stderr.pipe(out); } else { child.stdout.resume(); child.stderr.resume(); }
  let exited = null;
  child.on('exit', (code) => { exited = code ?? 'signal'; });

  const ready = (async () => {
    const until = Date.now() + timeoutMs;
    while (Date.now() < until) {
      if (exited !== null) throw new Error(`app exited (${exited}) before answering; see ${log ?? 'its output'}`);
      try { const r = await fetch(url); if (r.status < 500) return; } catch { /* not up yet */ }
      await new Promise((r) => setTimeout(r, 250));
    }
    throw new Error(`app did not answer at ${url} within ${timeoutMs / 1000}s`);
  })();

  async function stop() {
    if (exited !== null) return;
    const gone = new Promise((r) => child.once('exit', r));
    try { process.kill(-child.pid, 'SIGTERM'); } catch { return; }
    const t = setTimeout(() => { try { process.kill(-child.pid, 'SIGKILL'); } catch { } }, 10_000);
    await gone;
    clearTimeout(t);
    // wait until the port is free again
    for (let i = 0; i < 40; i++) { try { await fetch(url); } catch { return; } await new Promise((r) => setTimeout(r, 250)); }
  }

  return { ready, stop };
}
