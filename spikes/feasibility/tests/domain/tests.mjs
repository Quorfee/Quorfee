// Domain tests for the M0-05 feasibility spike.
// One test per AT in ../ACCEPTANCE_TESTS.md, in domain terms only. Each stack's
// adapter (../../adapters/) turns these actions into calls on that app.
// Each test is given a freshly started app with no data, unless it says otherwise.

import assert from 'node:assert/strict';

// ---- helpers ---------------------------------------------------------------

function ok(result, what) {
  assert.ok(result && result.ok, `${what} should succeed, but was refused: ${result && result.kind} ${result && result.message}`);
  return result.value;
}

// "Is refused" (RULE-1): nothing is saved, and the person is told which detail is wrong.
function refused(result, what, { kind, mentions } = {}) {
  assert.ok(result && !result.ok, `${what} should be refused, but succeeded`);
  if (kind) assert.equal(result.kind, kind, `${what}: refused as ${result.kind}, expected ${kind}. Message: ${result.message}`);
  for (const m of [].concat(mentions ?? [])) {
    const re = m instanceof RegExp ? m : new RegExp(escape(m), 'i');
    assert.match(result.message ?? '', re, `${what}: the message should mention ${re}`);
  }
}

const escape = (s) => s.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
const names = (list) => list.map((x) => x.name).sort();
const refs = (list) => list.map((x) => x.reference).sort((a, b) => num(a) - num(b));
const num = (ref) => Number(String(ref).replace(/^REQ-/, ''));
const byName = (list, name) => list.find((x) => x.name === name);
const x = (n) => 'x'.repeat(n);

function changesOf(entry) {
  return Object.fromEntries(entry.changes.map((c) => [c.detail, [c.before, c.after]]));
}

async function actors(p, ...list) {
  for (const name of list) ok(await p.addActor({ name }), `adding actor ${name}`);
}

// A new requirement is always Draft, so a "given" requirement with another status
// is created and then moved to that status.
async function req(p, title, { status, statement, ...extra } = {}) {
  const r = ok(await p.createRequirement({ title, statement: statement ?? `Statement for ${title}`, ...extra }), `creating ${title}`);
  if (!status || status === 'Draft') return r;
  return ok(await p.save(await p.open(r.reference), { status }), `setting ${r.reference} to ${status}`);
}

// ---- tests -----------------------------------------------------------------

export const tests = [
  {
    id: 'AT-01', title: 'Add an actor',
    async run(app) {
      const ana = app.person('Ana');
      ok(await ana.addActor({ name: 'Customer', description: 'Buys from us' }), 'adding Customer');
      const c = byName(await ana.actors(), 'Customer');
      assert.ok(c, 'Customer is listed');
      assert.equal(c.processCount, 0);
    },
  },
  {
    id: 'AT-02', title: "An actor's name is required and unique",
    async run(app) {
      const ana = app.person('Ana');
      await actors(ana, 'Customer');
      refused(await ana.addActor({ name: '' }), 'an actor with no name', { kind: 'invalid', mentions: 'name' });
      refused(await ana.addActor({ name: 'customer' }), 'a duplicate name', { kind: 'invalid', mentions: 'name' });
      refused(await ana.addActor({ name: x(81) }), 'an 81 character name', { kind: 'invalid', mentions: 'name' });
      assert.deepEqual(names(await ana.actors()), ['Customer']);
    },
  },
  {
    id: 'AT-03', title: 'A process involves several actors, and an actor several processes',
    async run(app) {
      const ana = app.person('Ana');
      await actors(ana, 'Customer', 'Finance team', 'Manager');
      ok(await ana.addProcess({ name: 'Approve an expense claim', actors: ['Finance team', 'Manager'] }), 'adding the first process');
      ok(await ana.addProcess({ name: 'Pay a supplier', actors: ['Finance team'] }), 'adding the second process');
      const ps = await ana.processes();
      assert.deepEqual([...byName(ps, 'Approve an expense claim').actors].sort(), ['Finance team', 'Manager']);
      assert.deepEqual(byName(ps, 'Pay a supplier').actors, ['Finance team']);
      const as = await ana.actors();
      assert.equal(byName(as, 'Finance team').processCount, 2);
      assert.equal(byName(as, 'Manager').processCount, 1);
      assert.equal(byName(as, 'Customer').processCount, 0);
    },
  },
  {
    id: 'AT-04', title: 'A process must involve at least one actor',
    async run(app) {
      const ana = app.person('Ana');
      await actors(ana, 'Manager');
      refused(await ana.addProcess({ name: 'Close the month', actors: [] }), 'a process with no actors', { kind: 'invalid', mentions: /actor/i });
      ok(await ana.addProcess({ name: 'Approve an expense claim', actors: ['Manager'] }), 'adding the process');
      refused(await ana.changeProcess('Approve an expense claim', { actors: [] }), 'removing its only actor', { kind: 'invalid', mentions: /actor/i });
      assert.deepEqual(byName(await ana.processes(), 'Approve an expense claim').actors, ['Manager']);
    },
  },
  {
    id: 'AT-05', title: "An actor in use can't be removed",
    async run(app) {
      const ana = app.person('Ana');
      await actors(ana, 'Manager', 'Finance team');
      ok(await ana.addProcess({ name: 'Approve an expense claim', actors: ['Manager'] }), 'adding the process');
      refused(await ana.removeActor('Manager'), 'removing an actor in use', { kind: 'in-use', mentions: 'Approve an expense claim' });
      ok(await ana.changeProcess('Approve an expense claim', { actors: ['Finance team'] }), 'changing the actor');
      ok(await ana.removeActor('Manager'), 'removing Manager');
      assert.deepEqual(names(await ana.actors()), ['Finance team']);
    },
  },
  {
    id: 'AT-06', title: "A process with requirements can't be removed; one without can",
    async run(app) {
      const ana = app.person('Ana');
      await actors(ana, 'Finance team');
      ok(await ana.addProcess({ name: 'Approve an expense claim', actors: ['Finance team'] }), 'adding process 1');
      ok(await ana.addProcess({ name: 'Pay a supplier', actors: ['Finance team'] }), 'adding process 2');
      const r = await req(ana, 'Claims over 500 need a second approver', { process: 'Approve an expense claim' });
      assert.equal(r.reference, 'REQ-1');
      refused(await ana.removeProcess('Approve an expense claim'), 'removing a process with requirements', { kind: 'in-use', mentions: /REQ-1\b/ });
      ok(await ana.removeProcess('Pay a supplier'), 'removing Pay a supplier');
      assert.deepEqual(names(await ana.processes()), ['Approve an expense claim']);
      assert.equal(byName(await ana.actors(), 'Finance team').processCount, 1);
    },
  },
  {
    id: 'AT-07', title: 'Create a requirement',
    async run(app) {
      const ana = app.person('Ana');
      const r = ok(await ana.createRequirement({ title: 'Claims over 500 need a second approver', statement: 'A claim over 500 needs a second approver.' }), 'creating');
      assert.equal(r.reference, 'REQ-1');
      assert.equal(r.priority, 'Should');
      assert.equal(r.status, 'Draft');
      const h = await ana.history('REQ-1');
      assert.equal(h.length, 1);
      assert.equal(h[0].created, true);
      assert.equal(h[0].by, 'Ana');
    },
  },
  {
    id: 'AT-08', title: 'References go up by one and are never reused',
    async run(app) {
      const ana = app.person('Ana');
      for (const t of ['One', 'Two', 'Three']) await req(ana, t);
      assert.deepEqual(refs(await ana.requirements({})), ['REQ-1', 'REQ-2', 'REQ-3']);
      ok(await ana.save(await ana.open('REQ-3'), { status: 'Rejected' }), 'rejecting REQ-3');
      const r4 = await req(ana, 'Four');
      assert.equal(r4.reference, 'REQ-4');
      const tried = await ana.tryChangeReference('REQ-1', 'REQ-99');
      assert.ok(!tried.ok, 'changing a reference should not be possible');
      assert.deepEqual(refs(await ana.requirements({})), ['REQ-1', 'REQ-2', 'REQ-3', 'REQ-4']);
    },
  },
  {
    id: 'AT-09', title: "A requirement's title and statement are checked",
    async run(app) {
      const ana = app.person('Ana');
      refused(await ana.createRequirement({ title: '', statement: 'Something' }), 'no title', { kind: 'invalid', mentions: 'title' });
      refused(await ana.createRequirement({ title: x(101), statement: 'Something' }), 'a 101 character title', { kind: 'invalid', mentions: 'title' });
      refused(await ana.createRequirement({ title: 'A title', statement: '' }), 'no statement', { kind: 'invalid', mentions: 'statement' });
      assert.deepEqual(await ana.requirements({}), []);
      assert.equal((await req(ana, 'First')).reference, 'REQ-1');
    },
  },
  {
    id: 'AT-23', title: 'A requirement can give its rationale',
    async run(app) {
      const ana = app.person('Ana');
      const r = await req(ana, 'One');
      assert.ok(!r.rationale, 'no rationale at first');
      ok(await ana.save(await ana.open('REQ-1'), { rationale: 'Auditors asked for it' }), 'setting the rationale');
      assert.equal((await ana.open('REQ-1')).rationale, 'Auditors asked for it');
      const h = await ana.history('REQ-1');
      assert.equal(h.length, 2);
      assert.equal(h[0].by, 'Ana');
      const [before, after] = changesOf(h[0]).rationale ?? [];
      assert.ok(!before, 'rationale before is none');
      assert.equal(after, 'Auditors asked for it');
      assert.deepEqual(Object.keys(changesOf(h[0])), ['rationale']);
      refused(await ana.save(await ana.open('REQ-1'), { rationale: x(1001) }), 'a 1001 character rationale', { kind: 'invalid', mentions: 'rationale' });
    },
  },
  {
    id: 'AT-10', title: 'Priority and status take only their listed values',
    async run(app) {
      const ana = app.person('Ana');
      await req(ana, 'One');
      refused(await ana.save(await ana.open('REQ-1'), { priority: 'Urgent' }), 'priority Urgent', { kind: 'invalid', mentions: 'priority' });
      refused(await ana.save(await ana.open('REQ-1'), { status: 'Done' }), 'status Done', { kind: 'invalid', mentions: 'status' });
      const r = await ana.open('REQ-1');
      assert.equal(r.priority, 'Should');
      assert.equal(r.status, 'Draft');
    },
  },
  {
    id: 'AT-11', title: "A refused save keeps the person's typing",
    screenOnly: true, // a screen behaviour: checked by hand, see FINDINGS.md
    async run() {},
  },
  {
    id: 'AT-12', title: 'Every saved change is recorded, once per save',
    async run(app) {
      const ana = app.person('Ana'), ben = app.person('Ben');
      await req(ana, 'One');
      ok(await ben.save(await ben.open('REQ-1'), { priority: 'Must', status: 'Proposed' }), "Ben's save");
      let h = await ben.history('REQ-1');
      assert.equal(h.length, 2, 'two entries');
      assert.equal(h[0].by, 'Ben');
      assert.deepEqual(changesOf(h[0]), { priority: ['Should', 'Must'], status: ['Draft', 'Proposed'] });
      assert.equal(h[1].created, true);
      assert.equal(h[1].by, 'Ana');
      ok(await ben.save(await ben.open('REQ-1'), {}), 'saving with no change');
      h = await ben.history('REQ-1');
      assert.equal(h.length, 2, 'saving with no change adds nothing');
    },
  },
  {
    id: 'AT-13', title: "Changing a requirement's process is recorded",
    async run(app) {
      const ana = app.person('Ana');
      await actors(ana, 'Finance team');
      const A = 'Approve an expense claim', P = 'Pay a supplier';
      ok(await ana.addProcess({ name: A, actors: ['Finance team'] }), 'adding A');
      ok(await ana.addProcess({ name: P, actors: ['Finance team'] }), 'adding P');
      await req(ana, 'One');
      for (const to of [A, P, null]) ok(await ana.save(await ana.open('REQ-1'), { process: to }), `setting process to ${to}`);
      const h = (await ana.history('REQ-1')).filter((e) => !e.created);
      assert.equal(h.length, 3);
      assert.deepEqual(h.map((e) => changesOf(e).process), [[P, null], [A, P], [null, A]]);
    },
  },
  {
    id: 'AT-14', title: 'Discussion on a requirement',
    async run(app) {
      const ana = app.person('Ana'), ben = app.person('Ben');
      await req(ana, 'One');
      const before = (await ana.history('REQ-1')).length;
      ok(await ana.addComment('REQ-1', 'Is 500 before or after tax?'), "Ana's comment");
      ok(await ben.addComment('REQ-1', 'After tax'), "Ben's comment");
      const d = await ana.discussion('REQ-1');
      assert.deepEqual(d.map((c) => [c.author, c.text]), [['Ana', 'Is 500 before or after tax?'], ['Ben', 'After tax']]);
      for (const c of d) assert.ok(c.writtenAt, 'each comment shows when it was written');
      assert.equal((await ana.history('REQ-1')).length, before, 'comments add no change record');
      assert.ok(!(await ana.tryEditComment('REQ-1', 0, 'Changed')).ok, 'editing a comment should not be possible');
      assert.ok(!(await ana.tryDeleteComment('REQ-1', 0)).ok, 'removing a comment should not be possible');
      assert.equal((await ana.discussion('REQ-1')).length, 2);
      assert.equal((await ana.discussion('REQ-1'))[0].text, 'Is 500 before or after tax?');
    },
  },
  {
    id: 'AT-15', title: 'A comment must have text',
    async run(app) {
      const ana = app.person('Ana');
      await req(ana, 'One');
      refused(await ana.addComment('REQ-1', ''), 'an empty comment', { kind: 'invalid', mentions: /text|comment/i });
      refused(await ana.addComment('REQ-1', x(2001)), 'a 2001 character comment', { kind: 'invalid', mentions: /text|comment/i });
      assert.deepEqual(await ana.discussion('REQ-1'), []);
    },
  },
  {
    id: 'AT-16', title: "Requirements can't be deleted",
    async run(app) {
      const ana = app.person('Ana');
      await req(ana, 'One');
      assert.ok(!(await ana.tryDeleteRequirement('REQ-1')).ok, 'deleting a requirement should not be possible');
      ok(await ana.save(await ana.open('REQ-1'), { status: 'Rejected' }), 'rejecting');
      const list = await ana.requirements({});
      assert.deepEqual(list.map((r) => [r.reference, r.status]), [['REQ-1', 'Rejected']]);
    },
  },
  {
    id: 'AT-17', title: "The list shows each requirement's key details",
    async run(app) {
      const ana = app.person('Ana');
      await actors(ana, 'Finance team');
      ok(await ana.addProcess({ name: 'Approve an expense claim', actors: ['Finance team'] }), 'adding the process');
      await req(ana, 'Claims over 500 need a second approver', { priority: 'Must', status: 'Proposed', process: 'Approve an expense claim' });
      await req(ana, 'Suppliers are paid within 30 days', { priority: 'Could' });
      const list = await ana.requirements({});
      const row = (ref) => { const r = list.find((x) => x.reference === ref); return [r.title, r.priority, r.status, r.process]; };
      assert.deepEqual(row('REQ-1'), ['Claims over 500 need a second approver', 'Must', 'Proposed', 'Approve an expense claim']);
      assert.deepEqual(row('REQ-2'), ['Suppliers are paid within 30 days', 'Could', 'Draft', null]);
    },
  },
  {
    id: 'AT-18', title: 'Search and filter the list',
    async run(app) {
      const ana = app.person('Ana');
      await req(ana, 'Claims over 500 need a second approver', { status: 'Proposed' });
      await req(ana, 'Suppliers are paid on time', { statement: 'The approver signs off each payment run.' });
      await req(ana, 'Monthly report', { status: 'Proposed' });
      assert.deepEqual(refs(await ana.requirements({ search: 'APPROVER' })), ['REQ-1', 'REQ-2']);
      assert.deepEqual(refs(await ana.requirements({ status: 'Proposed' })), ['REQ-1', 'REQ-3']);
      assert.deepEqual(refs(await ana.requirements({ search: 'approver', status: 'Proposed' })), ['REQ-1']);
    },
  },
  {
    id: 'AT-19', title: 'Two people change different things at the same time',
    async run(app) {
      const ana = app.person('Ana'), ben = app.person('Ben');
      await req(ana, 'One');
      await req(ana, 'Two');
      const [a, b] = [await ana.open('REQ-1'), await ben.open('REQ-2')];
      const [ra, rb] = await Promise.all([ana.save(a, { title: 'One, by Ana' }), ben.save(b, { title: 'Two, by Ben' })]);
      ok(ra, "Ana's save");
      ok(rb, "Ben's save");
      assert.equal((await ana.open('REQ-1')).title, 'One, by Ana');
      assert.equal((await ana.open('REQ-2')).title, 'Two, by Ben');
      assert.equal((await ana.history('REQ-1'))[0].by, 'Ana');
      assert.equal((await ana.history('REQ-2'))[0].by, 'Ben');
    },
  },
  {
    id: 'AT-20', title: 'Two people change the same thing at the same time',
    async run(app) {
      const ana = app.person('Ana'), ben = app.person('Ben');
      await req(ana, 'One');
      const a = await ana.open('REQ-1'), b = await ben.open('REQ-1');
      ok(await ana.save(a, { priority: 'Must' }), "Ana's save");
      const r = await ben.save(b, { title: 'One, retitled' });
      refused(r, "Ben's stale save", { kind: 'conflict' });
      assert.ok(r.current, 'Ben is shown the requirement as it is now');
      assert.equal(r.current.priority, 'Must');
      let now = await ana.open('REQ-1');
      assert.equal(now.priority, 'Must');
      assert.equal(now.title, 'One');
      assert.equal((await ana.history('REQ-1')).length, 2);
      ok(await ben.save(await ben.open('REQ-1'), { title: 'One, retitled' }), "Ben's second save");
      now = await ana.open('REQ-1');
      assert.equal(now.priority, 'Must');
      assert.equal(now.title, 'One, retitled');
      const h = await ana.history('REQ-1');
      assert.equal(h.length, 3);
      assert.deepEqual([h[0].by, h[1].by], ['Ben', 'Ana']);
    },
  },
  {
    id: 'AT-21', title: 'Data survives a restart',
    async run(app) {
      const ana = app.person('Ana');
      await seed(app);
      const before = await snapshot(ana);
      await app.restart();
      assert.deepEqual(await snapshot(app.person('Ana')), before);
      assert.equal((await req(app.person('Ana'), 'After restart')).reference, 'REQ-2');
    },
  },
  {
    id: 'AT-22', title: 'Data survives an upgrade',
    upgradeOnly: true, // run by the change scenario, see run.mjs --upgrade
    async run() {},
  },
];

// The data of AT-03, AT-12 and AT-14, used by AT-21 and the change scenario (AT-22).
export async function seed(app) {
  const ana = app.person('Ana'), ben = app.person('Ben');
  await actors(ana, 'Customer', 'Finance team', 'Manager');
  ok(await ana.addProcess({ name: 'Approve an expense claim', actors: ['Finance team', 'Manager'] }), 'process 1');
  ok(await ana.addProcess({ name: 'Pay a supplier', actors: ['Finance team'] }), 'process 2');
  ok(await ana.createRequirement({ title: 'Claims over 500 need a second approver', statement: 'A claim over 500 needs a second approver.', process: 'Approve an expense claim' }), 'REQ-1');
  ok(await ben.save(await ben.open('REQ-1'), { priority: 'Must', status: 'Proposed' }), "Ben's change");
  ok(await ana.addComment('REQ-1', 'Is 500 before or after tax?'), 'comment 1');
  ok(await ben.addComment('REQ-1', 'After tax'), 'comment 2');
}

// Everything a person can see, for comparing before and after a restart or upgrade.
export async function snapshot(p) {
  const strip = ({ token, version, ...rest }) => rest;
  const list = await p.requirements({});
  const reqs = [];
  for (const r of list) {
    const o = await p.open(r.reference);
    reqs.push({
      requirement: strip(Object.fromEntries(['reference', 'title', 'statement', 'rationale', 'priority', 'status', 'process'].map((k) => [k, o[k]]))),
      discussion: await p.discussion(r.reference),
      history: await p.history(r.reference),
    });
  }
  const sortBy = (k) => (a, b) => String(a[k]).localeCompare(String(b[k]));
  return {
    actors: (await p.actors()).sort(sortBy('name')),
    processes: (await p.processes()).map((x) => ({ ...x, actors: [...x.actors].sort() })).sort(sortBy('name')),
    requirements: reqs,
  };
}
