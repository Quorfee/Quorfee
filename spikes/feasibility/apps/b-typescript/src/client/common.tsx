import React, { useEffect, useState } from "react";
import { ApiFailure } from "./api.js";

// ---------- hash routing ----------

export function useRoute(): string[] {
  const read = () => window.location.hash.replace(/^#\/?/, "").split("/").filter(Boolean).map(decodeURIComponent);
  const [route, setRoute] = useState(read);
  useEffect(() => {
    const on = () => setRoute(read());
    window.addEventListener("hashchange", on);
    return () => window.removeEventListener("hashchange", on);
  }, []);
  return route;
}

export function go(path: string): void {
  window.location.hash = `#/${path}`;
}

// ---------- form bits ----------

export function Field(props: {
  label: string;
  hint?: string;
  error?: string;
  htmlFor?: string;
  children: React.ReactNode;
}) {
  return (
    <div className={`field${props.error ? " has-error" : ""}`}>
      <label htmlFor={props.htmlFor}>
        {props.label} {props.hint && <span className="hint">{props.hint}</span>}
      </label>
      {props.children}
      {props.error && (
        <div className="error" role="alert">
          {props.error}
        </div>
      )}
    </div>
  );
}

export function Banner({ kind, children }: { kind: "error" | "warn" | "ok"; children: React.ReactNode }) {
  return (
    <div className={`banner ${kind}`} role={kind === "ok" ? "status" : "alert"}>
      {children}
    </div>
  );
}

/** Shows the saved values after someone else changed the record first (NEED-2). */
export function ConflictBanner(props: {
  message: string;
  rows: [string, React.ReactNode][];
  onUseTheirs: () => void;
}) {
  return (
    <div className="banner warn current" role="alert">
      <strong>{props.message}</strong>
      <dl>
        {props.rows.map(([k, v]) => (
          <React.Fragment key={k}>
            <dt>{k}</dt>
            <dd>{v === "" || v === null ? <span className="muted">(blank)</span> : v}</dd>
          </React.Fragment>
        ))}
      </dl>
      <div>
        Your typing is kept below. Save again to make your change on top of theirs, or{" "}
        <button type="button" onClick={props.onUseTheirs}>
          discard my typing and show theirs
        </button>
      </div>
    </div>
  );
}

export function messageOf(err: unknown): string {
  if (err instanceof ApiFailure) return err.body.message;
  return err instanceof Error ? err.message : String(err);
}

export function Loading() {
  return <p className="muted">Loading…</p>;
}
