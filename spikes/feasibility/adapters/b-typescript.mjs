// Test adapter for app B (TypeScript). See README.md for the interface and
// ../apps/b-typescript/README.md for the app's API.

import { execFileSync } from 'node:child_process';
import { existsSync } from 'node:fs';
import { dirname, resolve, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { startApp } from './_process.mjs';

const appDir = resolve(dirname(fileURLToPath(import.meta.url)), '../apps/b-typescript');
const base = 'http://localhost:5200';

// `npm start` builds every time; build once per test run instead, then start the built server.
let built = false;
function build() {
  if (built) return;
  if (!existsSync(join(appDir, 'node_modules'))) execFileSync('npm', ['ci', '--no-audit', '--no-fund'], { cwd: appDir, stdio: 'ignore' });
  execFileSync('npm', ['run', 'build'], { cwd: appDir, stdio: 'ignore' });
  built = true;
}

export function create({ dataDir }) {
  let proc = null;
  const app = {
    async start() {
      build();
      proc = startApp({ command: 'node', args: ['dist/server/server/main.js'], cwd: appDir, dataDir, url: `${base}/api/actors`, log: `${dataDir}.log` });
      await proc.ready;
    },
    async stop() { if (proc) await proc.stop(); proc = null; },
    async restart() { await app.stop(); await app.start(); },
    person: (name) => person(name),
  };
  return app;
}

async function call(name, method, path, body) {
  const r = await fetch(base + path, {
    method,
    headers: { 'content-type': 'application/json', 'x-user-name': encodeURIComponent(name) },
    body: body === undefined ? undefined : JSON.stringify(body),
  });
  const text = await r.text();
  let json = null;
  try { json = text ? JSON.parse(text) : null; } catch { json = { message: text }; }
  return { status: r.status, json };
}

function result({ status, json }, map = (x) => x) {
  if (status < 300) return { ok: true, value: map(json) };
  const kind = json?.error === 'validation' ? 'invalid'
    : json?.error === 'blocked' ? 'in-use'
    : json?.error === 'conflict' ? 'conflict'
    : status === 404 ? 'not-found'
    : status === 405 ? 'not-allowed'
    : `other (${status} ${json?.error})`;
  const fields = json?.fieldErrors ? Object.entries(json.fieldErrors).map(([k, v]) => `${k}: ${v}`) : [];
  return { ok: false, kind, message: [json?.message, ...fields].filter(Boolean).join(' | '), current: json?.current ? toRequirement(json.current) : undefined };
}

const toRequirement = (r) => ({
  reference: r.reference, title: r.title, statement: r.statement, rationale: r.rationale ?? null, priority: r.priority,
  status: r.status, process: r.processName ?? null, version: r.version,
});

function person(name) {
  const get = async (path) => (await call(name, 'GET', path)).json;
  const actorsRaw = () => get('/api/actors');
  const processesRaw = () => get('/api/processes');
  const actorId = async (n) => (await actorsRaw()).find((a) => a.name === n)?.id ?? -1;
  const processId = async (n) => (await processesRaw()).find((p) => p.name === n)?.id ?? -1;
  const actorIds = async (list) => { const all = await actorsRaw(); return list.map((n) => all.find((a) => a.name === n)?.id ?? -1); };
  const processView = (p) => ({ name: p.name, description: p.description ?? '', actors: (p.actors ?? []).map((a) => a.name ?? a) });
  const commentsRaw = (ref) => get(`/api/requirements/${ref}/comments`);

  return {
    addActor: async ({ name: n, description }) => result(await call(name, 'POST', '/api/actors', { name: n, description })),
    async changeActor(n, changes) {
      const id = await actorId(n);
      const cur = await get(`/api/actors/${id}`);
      return result(await call(name, 'PUT', `/api/actors/${id}`, { version: cur?.version, ...changes }));
    },
    removeActor: async (n) => result(await call(name, 'DELETE', `/api/actors/${await actorId(n)}`)),
    actors: async () => (await actorsRaw()).map((a) => ({ name: a.name, description: a.description ?? '', processCount: a.processCount })),

    addProcess: async ({ name: n, description, actors }) =>
      result(await call(name, 'POST', '/api/processes', { name: n, description, actorIds: await actorIds(actors ?? []) })),
    async changeProcess(n, { actors, ...rest }) {
      const id = await processId(n);
      const cur = await get(`/api/processes/${id}`);
      const body = { version: cur?.version, ...rest };
      if (actors) body.actorIds = await actorIds(actors);
      return result(await call(name, 'PUT', `/api/processes/${id}`, body));
    },
    removeProcess: async (n) => result(await call(name, 'DELETE', `/api/processes/${await processId(n)}`)),
    processes: async () => (await processesRaw()).map(processView),

    async createRequirement({ title, statement, priority, status, process }) {
      const body = { title, statement, priority };
      if (status !== undefined) body.status = status;
      if (process) body.processId = await processId(process);
      return result(await call(name, 'POST', '/api/requirements', body), toRequirement);
    },
    open: async (ref) => toRequirement(await get(`/api/requirements/${ref}`)),
    async save(opened, changes) {
      const body = { version: opened.version };
      for (const k of ['title', 'statement', 'rationale', 'priority', 'status']) body[k] = k in changes ? changes[k] : opened[k];
      const proc = 'process' in changes ? changes.process : opened.process;
      body.processId = proc ? await processId(proc) : null;
      return result(await call(name, 'PUT', `/api/requirements/${opened.reference}`, body), toRequirement);
    },
    async requirements({ search, status } = {}) {
      const q = new URLSearchParams();
      if (search) q.set('search', search);
      if (status) q.set('status', status);
      return (await get(`/api/requirements?${q}`)).map((r) => ({ reference: r.reference, title: r.title, priority: r.priority, status: r.status, process: r.processName ?? null }));
    },
    addComment: async (ref, text) => result(await call(name, 'POST', `/api/requirements/${ref}/comments`, { text })),
    discussion: async (ref) => (await commentsRaw(ref)).map((c) => ({ author: c.author, text: c.text, writtenAt: c.writtenAt })),
    history: async (ref) => (await get(`/api/requirements/${ref}/history`)).map((h) => ({
      by: h.changedBy, at: h.changedAt, created: !!h.created, changes: (h.changes ?? []).map(({ detail, before, after }) => ({ detail, before, after })),
    })),

    // "No way to do it": refused, or the request has no effect.
    async tryChangeReference(ref, newRef) {
      const cur = await get(`/api/requirements/${ref}`);
      const r = await call(name, 'PUT', `/api/requirements/${ref}`, { version: cur.version, reference: newRef });
      const still = await call(name, 'GET', `/api/requirements/${ref}`);
      return { ok: still.status !== 200, seen: `${r.status}, reference unchanged: ${still.status === 200}` };
    },
    async tryDeleteRequirement(ref) {
      const r = await call(name, 'DELETE', `/api/requirements/${ref}`);
      const still = await call(name, 'GET', `/api/requirements/${ref}`);
      return { ok: still.status !== 200, seen: `${r.status}` };
    },
    async tryEditComment(ref, i, text) {
      const c = (await commentsRaw(ref))[i];
      const r = await call(name, 'PUT', `/api/requirements/${ref}/comments/${c.id}`, { text });
      return { ok: (await commentsRaw(ref))[i]?.text !== c.text, seen: `${r.status}` };
    },
    async tryDeleteComment(ref, i) {
      const before = (await commentsRaw(ref)).length;
      const c = (await commentsRaw(ref))[i];
      const r = await call(name, 'DELETE', `/api/requirements/${ref}/comments/${c.id}`);
      return { ok: (await commentsRaw(ref)).length !== before, seen: `${r.status}` };
    },
  };
}
