// Types shared by the server and the screens. These are the shapes of the JSON
// bodies exchanged over the /api HTTP interface.

export const PRIORITIES = ["Must", "Should", "Could", "Won't"] as const;
export type Priority = (typeof PRIORITIES)[number];

export const STATUSES = ["Draft", "Proposed", "Accepted", "Rejected"] as const;
export type Status = (typeof STATUSES)[number];

export const LIMITS = {
  personName: 80,
  actorName: 80,
  actorDescription: 1000,
  processName: 100,
  processDescription: 2000,
  requirementTitle: 100,
  requirementRationale: 1000,
  requirementStatement: 4000,
  commentText: 2000,
} as const;

export interface ActorSummary {
  id: number;
  name: string;
  description: string;
  version: number;
  processCount: number;
}

export interface ActorDetail extends ActorSummary {
  processes: { id: number; name: string }[];
}

export interface ProcessView {
  id: number;
  name: string;
  description: string;
  version: number;
  actorIds: number[];
  actors: { id: number; name: string }[];
  requirements: { reference: string; title: string }[];
}

export interface RequirementSummary {
  reference: string;
  title: string;
  priority: Priority;
  status: Status;
  processId: number | null;
  processName: string | null;
}

export interface Comment {
  id: number;
  text: string;
  author: string;
  writtenAt: string;
}

export type ChangeDetail = "title" | "statement" | "rationale" | "priority" | "status" | "process";

export interface DetailChange {
  detail: ChangeDetail;
  before: string | null;
  after: string | null;
}

export interface ChangeRecord {
  id: number;
  changedBy: string;
  changedAt: string;
  created: boolean;
  changes: DetailChange[];
}

export interface RequirementDetail extends RequirementSummary {
  statement: string;
  rationale: string; // "" when none
  version: number;
  comments: Comment[]; // oldest first
  history: ChangeRecord[]; // newest first
}

export interface ApiError {
  error: "validation" | "conflict" | "not_found" | "blocked" | "no_name" | "bad_request";
  message: string;
  fieldErrors?: Record<string, string>;
  current?: unknown;
  blockedBy?: { kind: "process" | "requirement"; id: number | string; name: string }[];
}
