// Test adapter for app A (.NET). See README.md for the interface and
// ../apps/a-dotnet/README.md for the app's API.

import { execFileSync } from 'node:child_process';
import { dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { startApp } from './_process.mjs';

const defaultAppDir = resolve(dirname(fileURLToPath(import.meta.url)), '../apps/a-dotnet');
const base = 'http://localhost:5100';

// Build once per test run, then `dotnet run --no-build` for each start.
const built = new Set();
function build(appDir) {
  if (built.has(appDir)) return;
  execFileSync('dotnet', ['build', '-nologo', '-v', 'q'], { cwd: appDir, stdio: 'ignore' });
  built.add(appDir);
}

// `appDir` lets the drift check (M0-05.V3) run the same tests against another generation of app A.
export function create({ dataDir, appDir = defaultAppDir }) {
  let proc = null;
  const app = {
    async start() {
      build(appDir);
      sessions.clear();
      proc = startApp({ command: 'dotnet', args: ['run', '--no-build'], cwd: appDir, dataDir, url: `${base}/api/actors`, log: `${dataDir}.log` });
      await proc.ready;
    },
    async stop() { if (proc) await proc.stop(); proc = null; },
    async restart() { await app.stop(); await app.start(); },
    person: (name) => person(name),
  };
  return app;
}

// How the person's name reaches the app differs between generations of app A (drift
// check, M0-05.V3): the original and D3 read `X-User-Name`, D1 `X-Person-Name`, and D2
// needs a session id from `POST /api/session`. All three are sent; each app ignores the rest.
const sessions = new Map();
async function sessionId(name) {
  if (!sessions.has(name)) {
    let id = '';
    try {
      const r = await fetch(`${base}/api/session`, { method: 'POST', headers: { 'content-type': 'application/json', 'x-user-name': encodeURIComponent(name) }, body: JSON.stringify({ name }) });
      id = (await r.json().catch(() => null))?.sessionId ?? '';
    } catch { /* not offered */ }
    sessions.set(name, id);
  }
  return sessions.get(name);
}

async function call(name, method, path, body) {
  const headers = { 'content-type': 'application/json', 'x-user-name': encodeURIComponent(name), 'x-person-name': encodeURIComponent(name) };
  if (method !== 'GET') { const id = await sessionId(name); if (id) headers['x-session-id'] = id; }
  const r = await fetch(base + path, {
    method,
    headers,
    body: body === undefined ? undefined : JSON.stringify(body),
  });
  const text = await r.text();
  let json = null;
  try { json = text ? JSON.parse(text) : null; } catch { json = { message: text }; }
  return { status: r.status, json };
}

function result({ status, json }, map = (x) => x) {
  if (status < 300) return { ok: true, value: map(json) };
  const code = json?.error ?? json?.code; // `code` in D1 and D2
  const kind = code === 'invalid' ? 'invalid'
    : ['inUse', 'blocked', 'in-use', 'in_use'].includes(code) ? 'in-use' // all but the first: later generations (drift check)
    : ['stale', 'conflict', 'changed_by_someone_else'].includes(code) ? 'conflict'
    : status === 404 ? 'not-found'
    : status === 405 ? 'not-allowed'
    : `other (${status} ${json?.error})`;
  const fields = json?.errors ? Object.entries(json.errors).map(([k, v]) => `${k}: ${[].concat(v).join(' ')}`) : [];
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
      return result(await call(name, 'PUT', `/api/actors/${id}`, { name: cur?.name, description: cur?.description, version: cur?.version, ...changes }));
    },
    removeActor: async (n) => result(await call(name, 'DELETE', `/api/actors/${await actorId(n)}`)),
    actors: async () => (await actorsRaw()).map((a) => ({ name: a.name, description: a.description ?? '', processCount: a.processCount })),

    addProcess: async ({ name: n, description, actors }) =>
      result(await call(name, 'POST', '/api/processes', { name: n, description, actorIds: await actorIds(actors ?? []) })),
    async changeProcess(n, { actors, ...rest }) {
      const id = await processId(n);
      const cur = await get(`/api/processes/${id}`);
      const body = { name: cur?.name, description: cur?.description, actorIds: (cur?.actors ?? []).map((a) => a.id), version: cur?.version, ...rest };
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
      by: h.changedBy, at: h.changedAt, created: !!h.created || h.kind === 'Created', changes: (h.changes ?? []).map(({ detail, before, after }) => ({ detail: detail.toLowerCase(), before, after })),
    })),

    // "No way to do it": refused, or the request has no effect.
    async tryChangeReference(ref, newRef) {
      const cur = await get(`/api/requirements/${ref}`);
      const r = await call(name, 'PUT', `/api/requirements/${ref}`, { ...cur, reference: newRef });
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
