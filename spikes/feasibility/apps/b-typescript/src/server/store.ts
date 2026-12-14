// JSON-file storage with a schema version and start-up upgrades.
//
// All data lives in one file, <data dir>/workbook.json. Every change is made on
// a copy of the data, written to a temporary file and then renamed over the
// real file, so a refused or failed change leaves nothing half-saved.

import fs from "node:fs";
import path from "node:path";
import type { ChangeRecord, Priority, Status } from "../shared/types.js";

export const CURRENT_SCHEMA_VERSION = 2;
const FILE_NAME = "workbook.json";

export interface StoredActor {
  id: number;
  name: string;
  description: string;
  version: number;
}

export interface StoredProcess {
  id: number;
  name: string;
  description: string;
  actorIds: number[];
  version: number;
}

export interface StoredRequirement {
  number: number; // reference is `REQ-${number}`
  title: string;
  statement: string;
  rationale: string; // "" when none (added in schema version 2)
  priority: Priority;
  status: Status;
  processId: number | null;
  version: number;
}

export interface StoredComment {
  id: number;
  requirementNumber: number;
  text: string;
  author: string;
  writtenAt: string;
}

export interface StoredChange extends ChangeRecord {
  requirementNumber: number;
}

export interface Data {
  schemaVersion: number;
  nextIds: { actor: number; process: number; requirement: number; comment: number; change: number };
  actors: StoredActor[];
  processes: StoredProcess[];
  requirements: StoredRequirement[];
  comments: StoredComment[];
  changes: StoredChange[];
}

export function emptyData(): Data {
  return {
    schemaVersion: CURRENT_SCHEMA_VERSION,
    nextIds: { actor: 1, process: 1, requirement: 1, comment: 1, change: 1 },
    actors: [],
    processes: [],
    requirements: [],
    comments: [],
    changes: [],
  };
}

// Upgrades: MIGRATIONS[n] turns data of schema version n into version n + 1.
// When the stored shape changes, bump CURRENT_SCHEMA_VERSION and add a step
// here; older files are then brought up to date when the app starts.
type Migration = (old: any) => any;
const MIGRATIONS: Record<number, Migration> = {
  // 1 -> 2: requirements gain an optional rationale. Existing requirements get
  // none (""). Nothing else changes: titles longer than the new 100-character
  // limit are kept exactly as they were (see DECISIONS.md), and no change
  // record is written, because nobody changed anything.
  1: (old) => ({
    ...old,
    requirements: (old.requirements ?? []).map((r: any) => ({
      ...r,
      rationale: typeof r.rationale === "string" ? r.rationale : "",
    })),
  }),
};

export function migrate(raw: any): { data: Data; upgradedFrom: number | null } {
  const from = typeof raw?.schemaVersion === "number" ? raw.schemaVersion : NaN;
  if (!Number.isInteger(from) || from < 1) {
    throw new Error(`Data file has no valid schemaVersion (found ${JSON.stringify(raw?.schemaVersion)}).`);
  }
  if (from > CURRENT_SCHEMA_VERSION) {
    throw new Error(
      `Data file is schema version ${from}, newer than this app understands (${CURRENT_SCHEMA_VERSION}). ` +
        `Refusing to start so the data is not damaged.`,
    );
  }
  let data = raw;
  for (let v = from; v < CURRENT_SCHEMA_VERSION; v++) {
    const step = MIGRATIONS[v];
    if (!step) throw new Error(`No upgrade step from schema version ${v}.`);
    data = step(data);
    data.schemaVersion = v + 1;
  }
  return { data: data as Data, upgradedFrom: from === CURRENT_SCHEMA_VERSION ? null : from };
}

export class Store {
  private data: Data;
  private readonly file: string;

  constructor(private readonly dir: string) {
    fs.mkdirSync(dir, { recursive: true });
    this.file = path.join(dir, FILE_NAME);
    if (fs.existsSync(this.file)) {
      const raw = JSON.parse(fs.readFileSync(this.file, "utf8"));
      const { data, upgradedFrom } = migrate(raw);
      this.data = data;
      if (upgradedFrom !== null) {
        // Keep the pre-upgrade file next to the new one, then save the upgraded data.
        fs.copyFileSync(this.file, path.join(dir, `${FILE_NAME}.v${upgradedFrom}.bak`));
        this.write(this.data);
        console.log(`Upgraded data from schema version ${upgradedFrom} to ${CURRENT_SCHEMA_VERSION}.`);
      }
    } else {
      this.data = emptyData();
      this.write(this.data);
    }
  }

  get filePath(): string {
    return this.file;
  }

  /** Read-only view of the current data. Callers must not modify it. */
  read(): Readonly<Data> {
    return this.data;
  }

  /**
   * Runs `change` on a copy of the data. If it throws, nothing is saved and the
   * error is passed on. Otherwise the copy is written to disk and becomes current.
   * Node runs this synchronously, so two requests can never interleave inside it.
   */
  update<T>(change: (draft: Data) => T): T {
    const draft = structuredClone(this.data);
    const result = change(draft);
    this.write(draft);
    this.data = draft;
    return result;
  }

  private write(data: Data): void {
    const tmp = `${this.file}.tmp`;
    fs.writeFileSync(tmp, JSON.stringify(data, null, 2), "utf8");
    fs.renameSync(tmp, this.file);
  }
}
