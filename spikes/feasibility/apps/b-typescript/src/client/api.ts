// Thin client for the app's own /api interface.

import type { ApiError } from "../shared/types.js";

const NAME_KEY = "qf-spike-user-name";

export function storedName(): string | null {
  return sessionStorage.getItem(NAME_KEY);
}

export function setStoredName(name: string | null): void {
  if (name) sessionStorage.setItem(NAME_KEY, name);
  else sessionStorage.removeItem(NAME_KEY);
}

export class ApiFailure extends Error {
  constructor(
    readonly status: number,
    readonly body: ApiError,
  ) {
    super(body.message);
  }
}

export async function api<T>(method: string, path: string, body?: unknown): Promise<T> {
  const headers: Record<string, string> = {};
  const name = storedName();
  if (name) headers["X-User-Name"] = encodeURIComponent(name);
  if (body !== undefined) headers["Content-Type"] = "application/json";
  let res: Response;
  try {
    res = await fetch(`/api${path}`, { method, headers, body: body === undefined ? undefined : JSON.stringify(body) });
  } catch {
    throw new ApiFailure(0, { error: "bad_request", message: "The app could not be reached. Check that it is running and try again." });
  }
  if (res.status === 204) return undefined as T;
  const data = await res.json().catch(() => null);
  if (!res.ok) {
    throw new ApiFailure(res.status, data ?? { error: "bad_request", message: `The app answered with an error (${res.status}).` });
  }
  return data as T;
}

export function formatWhen(iso: string): string {
  const d = new Date(iso);
  return d.toLocaleString(undefined, { dateStyle: "medium", timeStyle: "short" });
}
