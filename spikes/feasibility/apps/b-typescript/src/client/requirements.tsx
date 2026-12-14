import React, { useCallback, useEffect, useState } from "react";
import {
  LIMITS,
  PRIORITIES,
  STATUSES,
  type ChangeRecord,
  type Priority,
  type ProcessView,
  type RequirementDetail,
  type RequirementSummary,
  type Status,
} from "../shared/types.js";
import { api, ApiFailure, formatWhen } from "./api.js";
import { Banner, ConflictBanner, Field, Loading, go, messageOf } from "./common.js";

// ---------- list ----------

export function RequirementList() {
  const [search, setSearch] = useState("");
  const [status, setStatus] = useState("");
  const [rows, setRows] = useState<RequirementSummary[] | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    const q = new URLSearchParams();
    if (search.trim()) q.set("search", search);
    if (status) q.set("status", status);
    let stale = false;
    api<RequirementSummary[]>("GET", `/requirements?${q}`)
      .then((r) => !stale && (setRows(r), setError(null)))
      .catch((e) => !stale && setError(messageOf(e)));
    return () => {
      stale = true;
    };
  }, [search, status]);

  return (
    <>
      <h2>Requirements</h2>
      <div className="toolbar">
        <div>
          <label htmlFor="req-search">Search title and statement</label>
          <input id="req-search" type="text" value={search} onChange={(e) => setSearch(e.target.value)} placeholder="Text to find" />
        </div>
        <div>
          <label htmlFor="req-status">Status</label>
          <select id="req-status" value={status} onChange={(e) => setStatus(e.target.value)}>
            <option value="">All statuses</option>
            {STATUSES.map((s) => (
              <option key={s}>{s}</option>
            ))}
          </select>
        </div>
        <div className="spacer" />
        <button className="primary" onClick={() => go("requirements/new")}>
          New requirement
        </button>
      </div>
      {error && <Banner kind="error">{error}</Banner>}
      {!rows ? (
        <Loading />
      ) : rows.length === 0 ? (
        <p className="muted">{search || status ? "No requirements match." : "There are no requirements yet."}</p>
      ) : (
        <table>
          <thead>
            <tr>
              <th>Reference</th>
              <th>Title</th>
              <th>Priority</th>
              <th>Status</th>
              <th>Process</th>
            </tr>
          </thead>
          <tbody>
            {rows.map((r) => (
              <tr key={r.reference} className="clickable" onClick={() => go(`requirements/${r.reference}`)}>
                <td className="ref">
                  <a href={`#/requirements/${r.reference}`}>{r.reference}</a>
                </td>
                <td>{r.title}</td>
                <td>{r.priority}</td>
                <td>{r.status}</td>
                <td>{r.processName ?? ""}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </>
  );
}

// ---------- requirement screen ----------

interface Form {
  title: string;
  statement: string;
  rationale: string;
  priority: Priority;
  status: Status;
  processId: string; // "" = no process
}

const blankForm: Form = { title: "", statement: "", rationale: "", priority: "Should", status: "Draft", processId: "" };

function formOf(r: RequirementDetail): Form {
  return {
    title: r.title,
    statement: r.statement,
    rationale: r.rationale,
    priority: r.priority,
    status: r.status,
    processId: r.processId === null ? "" : String(r.processId),
  };
}

export function RequirementScreen({ reference }: { reference: string | null }) {
  const isNew = reference === null;
  const [processes, setProcesses] = useState<ProcessView[]>([]);
  const [detail, setDetail] = useState<RequirementDetail | null>(null);
  const [baseVersion, setBaseVersion] = useState<number | null>(null);
  const [form, setForm] = useState<Form>(blankForm);
  const [fieldErrors, setFieldErrors] = useState<Record<string, string>>({});
  const [banner, setBanner] = useState<{ kind: "error" | "ok"; text: string } | null>(null);
  const [conflict, setConflict] = useState<{ message: string; current: RequirementDetail } | null>(null);
  const [busy, setBusy] = useState(false);
  const [loadError, setLoadError] = useState<string | null>(null);

  const load = useCallback(async () => {
    try {
      setProcesses(await api<ProcessView[]>("GET", "/processes"));
      if (!isNew) {
        const r = await api<RequirementDetail>("GET", `/requirements/${encodeURIComponent(reference!)}`);
        setDetail(r);
        setForm(formOf(r));
        setBaseVersion(r.version);
      }
    } catch (e) {
      setLoadError(messageOf(e));
    }
  }, [reference, isNew]);

  useEffect(() => {
    setDetail(null);
    setForm(blankForm);
    setFieldErrors({});
    setBanner(null);
    setConflict(null);
    setLoadError(null);
    void load();
  }, [load]);

  const set = <K extends keyof Form>(k: K, v: Form[K]) => setForm((f) => ({ ...f, [k]: v }));

  async function save(e: React.FormEvent) {
    e.preventDefault();
    setBusy(true);
    setBanner(null);
    const payload = {
      title: form.title,
      statement: form.statement,
      rationale: form.rationale,
      priority: form.priority,
      processId: form.processId === "" ? null : Number(form.processId),
      ...(isNew ? {} : { status: form.status, version: baseVersion }),
    };
    try {
      const r = isNew
        ? await api<RequirementDetail>("POST", "/requirements", payload)
        : await api<RequirementDetail>("PUT", `/requirements/${encodeURIComponent(reference!)}`, payload);
      setFieldErrors({});
      setConflict(null);
      if (isNew) {
        go(`requirements/${r.reference}`);
      } else {
        setDetail(r);
        setForm(formOf(r));
        setBaseVersion(r.version);
        setBanner({ kind: "ok", text: r.version === baseVersion ? "Nothing had changed, so nothing new was recorded." : "Saved." });
      }
    } catch (err) {
      if (err instanceof ApiFailure && err.body.error === "validation") {
        setFieldErrors(err.body.fieldErrors ?? {});
        setBanner({ kind: "error", text: "Not saved. Please fix the problems shown below." });
      } else if (err instanceof ApiFailure && err.body.error === "conflict" && err.body.current) {
        const current = err.body.current as RequirementDetail;
        setConflict({ message: err.body.message, current });
        setDetail(current);
        setBaseVersion(current.version);
        setFieldErrors({});
      } else {
        setBanner({ kind: "error", text: messageOf(err) });
      }
    } finally {
      setBusy(false);
    }
  }

  function cancel() {
    go("requirements");
  }

  if (loadError) return <Banner kind="error">{loadError}</Banner>;
  if (!isNew && !detail) return <Loading />;

  const processName = (id: number | null) => (id === null ? "" : processes.find((p) => p.id === id)?.name ?? "");

  return (
    <>
      <p>
        <a href="#/requirements">← All requirements</a>
      </p>
      <h2>{isNew ? "New requirement" : <span className="ref">{detail!.reference}</span>}</h2>
      {banner && <Banner kind={banner.kind}>{banner.text}</Banner>}
      {conflict && (
        <ConflictBanner
          message={conflict.message}
          rows={[
            ["Title", conflict.current.title],
            ["Statement", conflict.current.statement],
            ["Rationale", conflict.current.rationale],
            ["Priority", conflict.current.priority],
            ["Status", conflict.current.status],
            ["Process", conflict.current.processName ?? ""],
          ]}
          onUseTheirs={() => {
            setForm(formOf(conflict.current));
            setConflict(null);
          }}
        />
      )}
      <form className="card" onSubmit={save} noValidate>
        {!isNew && (
          <Field label="Reference">
            <div className="ref">{detail!.reference}</div>
          </Field>
        )}
        <Field label="Title" hint={`(required, up to ${LIMITS.requirementTitle} characters)`} error={fieldErrors.title} htmlFor="title">
          <input id="title" type="text" value={form.title} onChange={(e) => set("title", e.target.value)} />
          {!fieldErrors.title && detail && [...detail.title].length > LIMITS.requirementTitle && (
            <div className="muted">
              This title was saved when titles could be longer, so it is {[...detail.title].length} characters. It is kept as it is; if you
              change it, the new title must be at most {LIMITS.requirementTitle} characters.
            </div>
          )}
        </Field>
        <Field
          label="Statement"
          hint={`(required, up to ${LIMITS.requirementStatement} characters)`}
          error={fieldErrors.statement}
          htmlFor="statement"
        >
          <textarea id="statement" value={form.statement} onChange={(e) => set("statement", e.target.value)} />
        </Field>
        <Field
          label="Rationale"
          hint={`(optional: why the business needs it, up to ${LIMITS.requirementRationale} characters)`}
          error={fieldErrors.rationale}
          htmlFor="rationale"
        >
          <textarea id="rationale" value={form.rationale} onChange={(e) => set("rationale", e.target.value)} />
        </Field>
        <div className="two-col">
          <Field label="Priority" error={fieldErrors.priority} htmlFor="priority">
            <select id="priority" value={form.priority} onChange={(e) => set("priority", e.target.value as Priority)}>
              {PRIORITIES.map((p) => (
                <option key={p}>{p}</option>
              ))}
            </select>
          </Field>
          <Field label="Status" hint={isNew ? "(a new requirement starts as Draft)" : undefined} error={fieldErrors.status} htmlFor="status">
            <select id="status" value={form.status} disabled={isNew} onChange={(e) => set("status", e.target.value as Status)}>
              {STATUSES.map((s) => (
                <option key={s}>{s}</option>
              ))}
            </select>
          </Field>
        </div>
        <Field label="Process" hint="(optional)" error={fieldErrors.processId} htmlFor="process">
          <select id="process" value={form.processId} onChange={(e) => set("processId", e.target.value)}>
            <option value="">(no process)</option>
            {processes.map((p) => (
              <option key={p.id} value={String(p.id)}>
                {p.name}
              </option>
            ))}
            {form.processId !== "" && !processes.some((p) => String(p.id) === form.processId) && (
              <option value={form.processId}>{processName(Number(form.processId)) || "(removed process)"}</option>
            )}
          </select>
        </Field>
        <div className="actions">
          <button className="primary" type="submit" disabled={busy}>
            {isNew ? "Create requirement" : "Save"}
          </button>
          <button type="button" onClick={cancel} disabled={busy}>
            Cancel
          </button>
        </div>
      </form>

      {!isNew && detail && (
        <>
          <Discussion
            reference={detail.reference}
            comments={detail.comments}
            onAdded={(r) => setDetail((d) => (d ? { ...d, comments: r.comments, history: r.history } : r))}
          />
          <History history={detail.history} />
        </>
      )}
    </>
  );
}

function Discussion(props: { reference: string; comments: RequirementDetail["comments"]; onAdded: (r: RequirementDetail) => void }) {
  const [text, setText] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  async function add(e: React.FormEvent) {
    e.preventDefault();
    setBusy(true);
    try {
      const r = await api<RequirementDetail>("POST", `/requirements/${encodeURIComponent(props.reference)}/comments`, { text });
      props.onAdded(r);
      setText("");
      setError(null);
    } catch (err) {
      setError(err instanceof ApiFailure && err.body.fieldErrors?.text ? err.body.fieldErrors.text : messageOf(err));
    } finally {
      setBusy(false);
    }
  }

  return (
    <section className="card">
      <h3>Discussion</h3>
      {props.comments.length === 0 && <p className="muted">No comments yet.</p>}
      {props.comments.map((c) => (
        <div className="comment" key={c.id}>
          <div className="meta">
            <strong>{c.author}</strong> · {formatWhen(c.writtenAt)}
          </div>
          {c.text}
        </div>
      ))}
      <form onSubmit={add} noValidate style={{ marginTop: "1rem" }}>
        <Field label="Add a comment" hint={`(up to ${LIMITS.commentText} characters)`} error={error ?? undefined} htmlFor="comment">
          <textarea id="comment" value={text} onChange={(e) => setText(e.target.value)} />
        </Field>
        <button type="submit" disabled={busy}>
          Add comment
        </button>
      </form>
    </section>
  );
}

const DETAIL_LABEL: Record<string, string> = {
  title: "Title",
  statement: "Statement",
  rationale: "Rationale",
  priority: "Priority",
  status: "Status",
  process: "Process",
};

function History({ history }: { history: ChangeRecord[] }) {
  const show = (v: string | null) => (v === null || v === "" ? <span className="muted">(none)</span> : <span className="val">{v}</span>);
  return (
    <section className="card">
      <h3>Change history</h3>
      {history.length === 0 && <p className="muted">No changes recorded.</p>}
      {history.map((h) => (
        <div className="change" key={h.id}>
          <div className="meta">
            <strong>{h.changedBy}</strong> · {formatWhen(h.changedAt)}
          </div>
          {h.created ? (
            <div>Created the requirement.</div>
          ) : (
            <ul>
              {h.changes.map((c) => (
                <li key={c.detail}>
                  {DETAIL_LABEL[c.detail]}: {show(c.before)} → {show(c.after)}
                </li>
              ))}
            </ul>
          )}
        </div>
      ))}
    </section>
  );
}
