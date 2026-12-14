// The workbook's rules: validation, the actions people can take, and the
// views the screens and the API read.

import {
  LIMITS,
  PRIORITIES,
  STATUSES,
  type ActorDetail,
  type ActorSummary,
  type ApiError,
  type ChangeRecord,
  type DetailChange,
  type Priority,
  type ProcessView,
  type RequirementDetail,
  type RequirementSummary,
  type Status,
} from "../shared/types.js";
import type { Data, StoredActor, StoredProcess, StoredRequirement, Store } from "./store.js";

export class AppError extends Error {
  constructor(
    readonly httpStatus: number,
    readonly body: ApiError,
  ) {
    super(body.message);
  }
}

const notFound = (message: string) => new AppError(404, { error: "not_found", message });
const badRequest = (message: string) => new AppError(400, { error: "bad_request", message });

function validationError(fieldErrors: Record<string, string>): AppError {
  const message = Object.values(fieldErrors).join(" ");
  return new AppError(400, { error: "validation", message, fieldErrors });
}

// ---------- small input helpers ----------

type Body = Record<string, unknown>;
type Errors = Record<string, string>;

function text(
  body: Body,
  key: string,
  label: string,
  max: number,
  opts: { required: boolean; trim: boolean },
  errors: Errors,
  fallback = "",
): string {
  const raw = body[key];
  if (raw === undefined || raw === null) {
    if (opts.required && fallback.trim() === "") errors[key] = `${label} is required.`;
    return fallback;
  }
  if (typeof raw !== "string") {
    errors[key] = `${label} must be text.`;
    return fallback;
  }
  const value = opts.trim ? raw.trim() : raw;
  if (opts.required && value.trim() === "") {
    errors[key] = `${label} is required.`;
  } else if ([...value].length > max) {
    errors[key] = `${label} must be at most ${max} characters; it is ${[...value].length}.`;
  }
  return value;
}

function sameName(a: string, b: string): boolean {
  return a.toLocaleLowerCase("en") === b.toLocaleLowerCase("en");
}

function parsePriority(raw: unknown, errors: Errors): Priority | undefined {
  if (typeof raw === "string") {
    const norm = raw.trim().toLowerCase().replace(/[’']/g, "");
    const found = PRIORITIES.find((p) => p.toLowerCase().replace("'", "") === norm);
    if (found) return found;
  }
  errors.priority = `Priority must be one of: ${PRIORITIES.join(", ")}.`;
  return undefined;
}

function parseStatus(raw: unknown, errors: Errors): Status | undefined {
  if (typeof raw === "string") {
    const found = STATUSES.find((s) => s.toLowerCase() === raw.trim().toLowerCase());
    if (found) return found;
  }
  errors.status = `Status must be one of: ${STATUSES.join(", ")}.`;
  return undefined;
}

function parseId(raw: unknown): number | null {
  if (typeof raw === "number" && Number.isInteger(raw)) return raw;
  if (typeof raw === "string" && /^\d+$/.test(raw.trim())) return Number(raw.trim());
  return null;
}

function requireVersion(body: Body): number {
  const v = parseId(body.version);
  if (v === null) {
    throw badRequest("The version you last saw is required (\"version\") so that other people's changes are not overwritten.");
  }
  return v;
}

export function parseReference(ref: string): number | null {
  const m = /^(?:req-)?(\d+)$/i.exec(ref.trim());
  return m ? Number(m[1]) : null;
}

const reference = (n: number) => `REQ-${n}`;
const now = () => new Date().toISOString();

// ---------- views ----------

function actorSummary(d: Readonly<Data>, a: StoredActor): ActorSummary {
  return {
    id: a.id,
    name: a.name,
    description: a.description,
    version: a.version,
    processCount: d.processes.filter((p) => p.actorIds.includes(a.id)).length,
  };
}

function actorDetail(d: Readonly<Data>, a: StoredActor): ActorDetail {
  const processes = d.processes
    .filter((p) => p.actorIds.includes(a.id))
    .map((p) => ({ id: p.id, name: p.name }))
    .sort((x, y) => x.name.localeCompare(y.name));
  return { ...actorSummary(d, a), processes };
}

function processView(d: Readonly<Data>, p: StoredProcess): ProcessView {
  const actors = p.actorIds
    .map((id) => d.actors.find((a) => a.id === id))
    .filter((a): a is StoredActor => !!a)
    .map((a) => ({ id: a.id, name: a.name }))
    .sort((x, y) => x.name.localeCompare(y.name));
  return {
    id: p.id,
    name: p.name,
    description: p.description,
    version: p.version,
    actorIds: actors.map((a) => a.id),
    actors,
    requirements: d.requirements
      .filter((r) => r.processId === p.id)
      .sort((x, y) => x.number - y.number)
      .map((r) => ({ reference: reference(r.number), title: r.title })),
  };
}

function processName(d: Readonly<Data>, id: number | null): string | null {
  if (id === null) return null;
  return d.processes.find((p) => p.id === id)?.name ?? null;
}

function requirementSummary(d: Readonly<Data>, r: StoredRequirement): RequirementSummary {
  return {
    reference: reference(r.number),
    title: r.title,
    priority: r.priority,
    status: r.status,
    processId: r.processId,
    processName: processName(d, r.processId),
  };
}

function requirementDetail(d: Readonly<Data>, r: StoredRequirement): RequirementDetail {
  const comments = d.comments
    .filter((c) => c.requirementNumber === r.number)
    .sort((a, b) => a.id - b.id)
    .map(({ id, text, author, writtenAt }) => ({ id, text, author, writtenAt }));
  const history: ChangeRecord[] = d.changes
    .filter((c) => c.requirementNumber === r.number)
    .sort((a, b) => b.id - a.id)
    .map(({ id, changedBy, changedAt, created, changes }) => ({ id, changedBy, changedAt, created, changes }));
  return { ...requirementSummary(d, r), statement: r.statement, rationale: r.rationale, version: r.version, comments, history };
}

// ---------- the workbook ----------

export class Workbook {
  constructor(private readonly store: Store) {}

  // ----- the person's name -----

  static checkPersonName(raw: unknown): string {
    const errors: Errors = {};
    const name = text({ name: raw }, "name", "Your name", LIMITS.personName, { required: true, trim: true }, errors);
    if (errors.name) throw validationError(errors);
    return name;
  }

  // ----- actors -----

  listActors(): ActorSummary[] {
    const d = this.store.read();
    return d.actors.map((a) => actorSummary(d, a)).sort((x, y) => x.name.localeCompare(y.name));
  }

  getActor(id: number): ActorDetail {
    const d = this.store.read();
    return actorDetail(d, this.findActor(d, id));
  }

  createActor(body: Body): ActorDetail {
    return this.store.update((d) => {
      const { name, description } = this.validateActor(d, body, null);
      const a: StoredActor = { id: d.nextIds.actor++, name, description, version: 1 };
      d.actors.push(a);
      return actorDetail(d, a);
    });
  }

  updateActor(id: number, body: Body): ActorDetail {
    return this.store.update((d) => {
      const a = this.findActor(d, id);
      this.checkVersion(requireVersion(body), a.version, "actor", actorDetail(d, a));
      const { name, description } = this.validateActor(d, body, a);
      if (name !== a.name || description !== a.description) {
        a.name = name;
        a.description = description;
        a.version++;
      }
      return actorDetail(d, a);
    });
  }

  deleteActor(id: number, version: number | null): void {
    this.store.update((d) => {
      const a = this.findActor(d, id);
      if (version !== null) this.checkVersion(version, a.version, "actor", actorDetail(d, a));
      const using = d.processes.filter((p) => p.actorIds.includes(id));
      if (using.length > 0) {
        const names = using.map((p) => `"${p.name}"`).join(", ");
        throw new AppError(409, {
          error: "blocked",
          message: `The actor "${a.name}" can't be removed because ${using.length === 1 ? "this process involves" : "these processes involve"} it: ${names}. Take it out of ${using.length === 1 ? "that process" : "those processes"} first.`,
          blockedBy: using.map((p) => ({ kind: "process", id: p.id, name: p.name })),
        });
      }
      d.actors = d.actors.filter((x) => x.id !== id);
    });
  }

  private validateActor(d: Data, body: Body, existing: StoredActor | null) {
    const errors: Errors = {};
    const name = text(body, "name", "Name", LIMITS.actorName, { required: true, trim: true }, errors, existing?.name ?? "");
    const description = text(
      body,
      "description",
      "Description",
      LIMITS.actorDescription,
      { required: false, trim: true },
      errors,
      existing?.description ?? "",
    );
    if (!errors.name) {
      const clash = d.actors.find((a) => a.id !== existing?.id && sameName(a.name, name));
      if (clash) errors.name = `There is already an actor called "${clash.name}". Names must be different (ignoring upper and lower case).`;
    }
    if (Object.keys(errors).length) throw validationError(errors);
    return { name, description };
  }

  private findActor(d: Readonly<Data>, id: number): StoredActor {
    const a = d.actors.find((x) => x.id === id);
    if (!a) throw notFound(`There is no actor with id ${id}. Someone may have removed it.`);
    return a;
  }

  // ----- processes -----

  listProcesses(): ProcessView[] {
    const d = this.store.read();
    return d.processes.map((p) => processView(d, p)).sort((x, y) => x.name.localeCompare(y.name));
  }

  getProcess(id: number): ProcessView {
    const d = this.store.read();
    return processView(d, this.findProcess(d, id));
  }

  createProcess(body: Body): ProcessView {
    return this.store.update((d) => {
      const v = this.validateProcess(d, body, null);
      const p: StoredProcess = { id: d.nextIds.process++, ...v, version: 1 };
      d.processes.push(p);
      return processView(d, p);
    });
  }

  updateProcess(id: number, body: Body): ProcessView {
    return this.store.update((d) => {
      const p = this.findProcess(d, id);
      this.checkVersion(requireVersion(body), p.version, "process", processView(d, p));
      const v = this.validateProcess(d, body, p);
      const sameActors = v.actorIds.length === p.actorIds.length && v.actorIds.every((x) => p.actorIds.includes(x));
      if (v.name !== p.name || v.description !== p.description || !sameActors) {
        Object.assign(p, v);
        p.version++;
      }
      return processView(d, p);
    });
  }

  deleteProcess(id: number, version: number | null): void {
    this.store.update((d) => {
      const p = this.findProcess(d, id);
      if (version !== null) this.checkVersion(version, p.version, "process", processView(d, p));
      const reqs = d.requirements.filter((r) => r.processId === id).sort((a, b) => a.number - b.number);
      if (reqs.length > 0) {
        const list = reqs.map((r) => `${reference(r.number)} "${r.title}"`).join(", ");
        throw new AppError(409, {
          error: "blocked",
          message: `The process "${p.name}" can't be removed because ${reqs.length === 1 ? "this requirement belongs" : "these requirements belong"} to it: ${list}. Move ${reqs.length === 1 ? "it" : "them"} to another process, or to no process, first.`,
          blockedBy: reqs.map((r) => ({ kind: "requirement", id: reference(r.number), name: r.title })),
        });
      }
      // RULE-4: the process's links to actors go with it; the actors stay.
      d.processes = d.processes.filter((x) => x.id !== id);
    });
  }

  private validateProcess(d: Data, body: Body, existing: StoredProcess | null) {
    const errors: Errors = {};
    const name = text(body, "name", "Name", LIMITS.processName, { required: true, trim: true }, errors, existing?.name ?? "");
    const description = text(
      body,
      "description",
      "Description",
      LIMITS.processDescription,
      { required: false, trim: true },
      errors,
      existing?.description ?? "",
    );
    if (!errors.name) {
      const clash = d.processes.find((p) => p.id !== existing?.id && sameName(p.name, name));
      if (clash) errors.name = `There is already a process called "${clash.name}". Names must be different (ignoring upper and lower case).`;
    }
    let actorIds: number[] = existing?.actorIds ?? [];
    const raw = body.actorIds;
    if (raw !== undefined || !existing) {
      if (!Array.isArray(raw)) {
        errors.actorIds = "Choose at least one actor involved in this process.";
        actorIds = [];
      } else {
        const ids = raw.map(parseId);
        const unknown = raw.filter((_, i) => ids[i] === null || !d.actors.some((a) => a.id === ids[i]));
        actorIds = [...new Set(ids.filter((x): x is number => x !== null && d.actors.some((a) => a.id === x)))];
        if (unknown.length) {
          errors.actorIds = `These actors don't exist (someone may have removed them): ${unknown.map((u) => JSON.stringify(u)).join(", ")}.`;
        } else if (actorIds.length === 0) {
          errors.actorIds = "Choose at least one actor involved in this process.";
        }
      }
    }
    if (Object.keys(errors).length) throw validationError(errors);
    return { name, description, actorIds };
  }

  private findProcess(d: Readonly<Data>, id: number): StoredProcess {
    const p = d.processes.find((x) => x.id === id);
    if (!p) throw notFound(`There is no process with id ${id}. Someone may have removed it.`);
    return p;
  }

  // ----- requirements -----

  listRequirements(filter: { search?: string; status?: string }): RequirementSummary[] {
    const d = this.store.read();
    let status: Status | undefined;
    if (filter.status) {
      const errors: Errors = {};
      status = parseStatus(filter.status, errors);
      if (errors.status) throw validationError(errors);
    }
    const needle = filter.search?.trim().toLocaleLowerCase("en") ?? "";
    return d.requirements
      .filter((r) => !status || r.status === status)
      .filter(
        (r) =>
          !needle ||
          r.title.toLocaleLowerCase("en").includes(needle) ||
          r.statement.toLocaleLowerCase("en").includes(needle),
      )
      .sort((a, b) => a.number - b.number)
      .map((r) => requirementSummary(d, r));
  }

  getRequirement(ref: string): RequirementDetail {
    const d = this.store.read();
    return requirementDetail(d, this.findRequirement(d, ref));
  }

  createRequirement(body: Body, person: string): RequirementDetail {
    return this.store.update((d) => {
      const errors: Errors = {};
      const v = this.validateRequirement(d, body, null, errors);
      if (body.status !== undefined && body.status !== null && v.status !== "Draft" && !errors.status) {
        errors.status = "A new requirement always starts as Draft. Change its status after it has been created.";
      }
      if (Object.keys(errors).length) throw validationError(errors);
      const r: StoredRequirement = { number: d.nextIds.requirement++, ...v, status: "Draft", version: 1 };
      d.requirements.push(r);
      d.changes.push({
        id: d.nextIds.change++,
        requirementNumber: r.number,
        changedBy: person,
        changedAt: now(),
        created: true,
        changes: [],
      });
      return requirementDetail(d, r);
    });
  }

  updateRequirement(ref: string, body: Body, person: string): RequirementDetail {
    return this.store.update((d) => {
      const r = this.findRequirement(d, ref);
      this.checkVersion(requireVersion(body), r.version, "requirement", requirementDetail(d, r));
      const errors: Errors = {};
      const v = this.validateRequirement(d, body, r, errors);
      if (Object.keys(errors).length) throw validationError(errors);

      const changes: DetailChange[] = [];
      const note = (detail: DetailChange["detail"], before: string | null, after: string | null) => {
        if (before !== after) changes.push({ detail, before, after });
      };
      note("title", r.title, v.title);
      note("statement", r.statement, v.statement);
      note("rationale", r.rationale || null, v.rationale || null);
      note("priority", r.priority, v.priority);
      note("status", r.status, v.status);
      if (r.processId !== v.processId) {
        changes.push({ detail: "process", before: processName(d, r.processId), after: processName(d, v.processId) });
      }
      if (changes.length > 0) {
        Object.assign(r, v);
        r.version++;
        d.changes.push({
          id: d.nextIds.change++,
          requirementNumber: r.number,
          changedBy: person,
          changedAt: now(),
          created: false,
          changes,
        });
      }
      return requirementDetail(d, r);
    });
  }

  addComment(ref: string, body: Body, person: string): RequirementDetail {
    return this.store.update((d) => {
      const r = this.findRequirement(d, ref);
      const errors: Errors = {};
      const t = text(body, "text", "Comment", LIMITS.commentText, { required: true, trim: true }, errors);
      if (Object.keys(errors).length) throw validationError(errors);
      d.comments.push({ id: d.nextIds.comment++, requirementNumber: r.number, text: t, author: person, writtenAt: now() });
      return requirementDetail(d, r);
    });
  }

  private validateRequirement(d: Data, body: Body, existing: StoredRequirement | null, errors: Errors) {
    const title = text(body, "title", "Title", LIMITS.requirementTitle, { required: true, trim: true }, errors, existing?.title ?? "");
    // A title saved before the limit was lowered to 100 characters may be longer.
    // It is kept as it is while nobody changes it; a new or changed title must fit.
    if (existing && title === existing.title && errors.title && title.trim() !== "") delete errors.title;
    const rationale = text(
      body,
      "rationale",
      "Rationale",
      LIMITS.requirementRationale,
      { required: false, trim: true },
      errors,
      existing?.rationale ?? "",
    );
    const statement = text(
      body,
      "statement",
      "Statement",
      LIMITS.requirementStatement,
      { required: true, trim: true },
      errors,
      existing?.statement ?? "",
    );
    let priority: Priority = existing?.priority ?? "Should";
    if (body.priority !== undefined && body.priority !== null && body.priority !== "") {
      priority = parsePriority(body.priority, errors) ?? priority;
    }
    let status: Status = existing?.status ?? "Draft";
    if (body.status !== undefined && body.status !== null && body.status !== "") {
      status = parseStatus(body.status, errors) ?? status;
    }
    let processId: number | null = existing?.processId ?? null;
    if (body.processId !== undefined) {
      if (body.processId === null || body.processId === "") {
        processId = null;
      } else {
        const id = parseId(body.processId);
        if (id === null || !d.processes.some((p) => p.id === id)) {
          errors.processId = `The chosen process doesn't exist (someone may have removed it). Choose another process or none.`;
        } else {
          processId = id;
        }
      }
    }
    return { title, statement, rationale, priority, status, processId };
  }

  private findRequirement(d: Readonly<Data>, ref: string): StoredRequirement {
    const n = parseReference(ref);
    const r = n === null ? undefined : d.requirements.find((x) => x.number === n);
    if (!r) throw notFound(`There is no requirement ${n === null ? JSON.stringify(ref) : reference(n)}.`);
    return r;
  }

  // ----- concurrent changes (NEED-2) -----

  private checkVersion(seen: number, actual: number, what: string, current: unknown): void {
    if (seen !== actual) {
      throw new AppError(409, {
        error: "conflict",
        message: `Someone else changed this ${what} after you opened it, so your changes were not saved. Here is how it is now; make your change again if you still want it.`,
        current,
      });
    }
  }
}
