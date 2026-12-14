import React, { useEffect, useState } from "react";
import { LIMITS, type ActorDetail, type ActorSummary, type ProcessView } from "../shared/types.js";
import { api, ApiFailure } from "./api.js";
import { Banner, ConflictBanner, Field, Loading, go, messageOf } from "./common.js";

// ---------- actors ----------

export function ActorList() {
  const [rows, setRows] = useState<ActorSummary[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => {
    api<ActorSummary[]>("GET", "/actors").then(setRows, (e) => setError(messageOf(e)));
  }, []);
  return (
    <>
      <h2>Actors</h2>
      <div className="toolbar">
        <div className="spacer" />
        <button className="primary" onClick={() => go("actors/new")}>
          New actor
        </button>
      </div>
      {error && <Banner kind="error">{error}</Banner>}
      {!rows ? (
        <Loading />
      ) : rows.length === 0 ? (
        <p className="muted">There are no actors yet.</p>
      ) : (
        <table>
          <thead>
            <tr>
              <th>Name</th>
              <th>Processes involving them</th>
            </tr>
          </thead>
          <tbody>
            {rows.map((a) => (
              <tr key={a.id} className="clickable" onClick={() => go(`actors/${a.id}`)}>
                <td>
                  <a href={`#/actors/${a.id}`}>{a.name}</a>
                </td>
                <td>{a.processCount}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </>
  );
}

export function ActorScreen({ id }: { id: number | null }) {
  const isNew = id === null;
  const [detail, setDetail] = useState<ActorDetail | null>(null);
  const [version, setVersion] = useState<number | null>(null);
  const [name, setName] = useState("");
  const [description, setDescription] = useState("");
  const [fieldErrors, setFieldErrors] = useState<Record<string, string>>({});
  const [banner, setBanner] = useState<string | null>(null);
  const [conflict, setConflict] = useState<{ message: string; current: ActorDetail } | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    if (isNew) return;
    api<ActorDetail>("GET", `/actors/${id}`).then(
      (a) => {
        setDetail(a);
        setVersion(a.version);
        setName(a.name);
        setDescription(a.description);
      },
      (e) => setLoadError(messageOf(e)),
    );
  }, [id, isNew]);

  function handle(err: unknown) {
    if (err instanceof ApiFailure && err.body.error === "validation") {
      setFieldErrors(err.body.fieldErrors ?? {});
      setBanner("Not saved. Please fix the problems shown below.");
    } else if (err instanceof ApiFailure && err.body.error === "conflict" && err.body.current) {
      const current = err.body.current as ActorDetail;
      setConflict({ message: err.body.message, current });
      setDetail(current);
      setVersion(current.version);
      setFieldErrors({});
      setBanner(null);
    } else {
      setBanner(messageOf(err));
    }
  }

  async function save(e: React.FormEvent) {
    e.preventDefault();
    setBusy(true);
    try {
      if (isNew) await api("POST", "/actors", { name, description });
      else await api("PUT", `/actors/${id}`, { name, description, version });
      go("actors");
    } catch (err) {
      handle(err);
    } finally {
      setBusy(false);
    }
  }

  async function remove() {
    if (!window.confirm(`Remove the actor "${detail?.name}"?`)) return;
    setBusy(true);
    try {
      await api("DELETE", `/actors/${id}?version=${version}`);
      go("actors");
    } catch (err) {
      handle(err);
    } finally {
      setBusy(false);
    }
  }

  if (loadError) return <Banner kind="error">{loadError}</Banner>;
  if (!isNew && !detail) return <Loading />;

  return (
    <>
      <p>
        <a href="#/actors">← All actors</a>
      </p>
      <h2>{isNew ? "New actor" : `Actor: ${detail!.name}`}</h2>
      {banner && <Banner kind="error">{banner}</Banner>}
      {conflict && (
        <ConflictBanner
          message={conflict.message}
          rows={[
            ["Name", conflict.current.name],
            ["Description", conflict.current.description],
          ]}
          onUseTheirs={() => {
            setName(conflict.current.name);
            setDescription(conflict.current.description);
            setConflict(null);
          }}
        />
      )}
      <form className="card" onSubmit={save} noValidate>
        <Field label="Name" hint={`(required, up to ${LIMITS.actorName} characters)`} error={fieldErrors.name} htmlFor="name">
          <input id="name" type="text" value={name} onChange={(e) => setName(e.target.value)} />
        </Field>
        <Field
          label="Description"
          hint={`(optional, up to ${LIMITS.actorDescription} characters)`}
          error={fieldErrors.description}
          htmlFor="description"
        >
          <textarea id="description" value={description} onChange={(e) => setDescription(e.target.value)} />
        </Field>
        {!isNew && (
          <Field label="Processes involving this actor">
            {detail!.processes.length === 0 ? (
              <div className="muted">None</div>
            ) : (
              <ul>
                {detail!.processes.map((p) => (
                  <li key={p.id}>
                    <a href={`#/processes/${p.id}`}>{p.name}</a>
                  </li>
                ))}
              </ul>
            )}
          </Field>
        )}
        <div className="actions">
          <button className="primary" type="submit" disabled={busy}>
            {isNew ? "Add actor" : "Save"}
          </button>
          <button type="button" onClick={() => go("actors")} disabled={busy}>
            Cancel
          </button>
          {!isNew && (
            <>
              <div style={{ flex: 1 }} />
              <button type="button" className="danger" onClick={remove} disabled={busy}>
                Remove actor
              </button>
            </>
          )}
        </div>
      </form>
    </>
  );
}

// ---------- processes ----------

export function ProcessList() {
  const [rows, setRows] = useState<ProcessView[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => {
    api<ProcessView[]>("GET", "/processes").then(setRows, (e) => setError(messageOf(e)));
  }, []);
  return (
    <>
      <h2>Processes</h2>
      <div className="toolbar">
        <div className="spacer" />
        <button className="primary" onClick={() => go("processes/new")}>
          New process
        </button>
      </div>
      {error && <Banner kind="error">{error}</Banner>}
      {!rows ? (
        <Loading />
      ) : rows.length === 0 ? (
        <p className="muted">There are no processes yet.</p>
      ) : (
        <table>
          <thead>
            <tr>
              <th>Name</th>
              <th>Actors involved</th>
            </tr>
          </thead>
          <tbody>
            {rows.map((p) => (
              <tr key={p.id} className="clickable" onClick={() => go(`processes/${p.id}`)}>
                <td>
                  <a href={`#/processes/${p.id}`}>{p.name}</a>
                </td>
                <td>{p.actors.map((a) => a.name).join(", ")}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </>
  );
}

export function ProcessScreen({ id }: { id: number | null }) {
  const isNew = id === null;
  const [actors, setActors] = useState<ActorSummary[]>([]);
  const [detail, setDetail] = useState<ProcessView | null>(null);
  const [version, setVersion] = useState<number | null>(null);
  const [name, setName] = useState("");
  const [description, setDescription] = useState("");
  const [actorIds, setActorIds] = useState<number[]>([]);
  const [fieldErrors, setFieldErrors] = useState<Record<string, string>>({});
  const [banner, setBanner] = useState<string | null>(null);
  const [conflict, setConflict] = useState<{ message: string; current: ProcessView } | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    (async () => {
      try {
        setActors(await api<ActorSummary[]>("GET", "/actors"));
        if (!isNew) {
          const p = await api<ProcessView>("GET", `/processes/${id}`);
          setDetail(p);
          setVersion(p.version);
          setName(p.name);
          setDescription(p.description);
          setActorIds(p.actorIds);
        }
      } catch (e) {
        setLoadError(messageOf(e));
      }
    })();
  }, [id, isNew]);

  function handle(err: unknown) {
    if (err instanceof ApiFailure && err.body.error === "validation") {
      setFieldErrors(err.body.fieldErrors ?? {});
      setBanner("Not saved. Please fix the problems shown below.");
    } else if (err instanceof ApiFailure && err.body.error === "conflict" && err.body.current) {
      const current = err.body.current as ProcessView;
      setConflict({ message: err.body.message, current });
      setDetail(current);
      setVersion(current.version);
      setFieldErrors({});
      setBanner(null);
    } else {
      setBanner(messageOf(err));
    }
  }

  async function save(e: React.FormEvent) {
    e.preventDefault();
    setBusy(true);
    try {
      if (isNew) await api("POST", "/processes", { name, description, actorIds });
      else await api("PUT", `/processes/${id}`, { name, description, actorIds, version });
      go("processes");
    } catch (err) {
      handle(err);
    } finally {
      setBusy(false);
    }
  }

  async function remove() {
    if (!window.confirm(`Remove the process "${detail?.name}"? The actors it involves are kept.`)) return;
    setBusy(true);
    try {
      await api("DELETE", `/processes/${id}?version=${version}`);
      go("processes");
    } catch (err) {
      handle(err);
    } finally {
      setBusy(false);
    }
  }

  const toggle = (actorId: number) =>
    setActorIds((ids) => (ids.includes(actorId) ? ids.filter((x) => x !== actorId) : [...ids, actorId]));

  if (loadError) return <Banner kind="error">{loadError}</Banner>;
  if (!isNew && !detail) return <Loading />;

  return (
    <>
      <p>
        <a href="#/processes">← All processes</a>
      </p>
      <h2>{isNew ? "New process" : `Process: ${detail!.name}`}</h2>
      {banner && <Banner kind="error">{banner}</Banner>}
      {conflict && (
        <ConflictBanner
          message={conflict.message}
          rows={[
            ["Name", conflict.current.name],
            ["Description", conflict.current.description],
            ["Actors involved", conflict.current.actors.map((a) => a.name).join(", ")],
          ]}
          onUseTheirs={() => {
            setName(conflict.current.name);
            setDescription(conflict.current.description);
            setActorIds(conflict.current.actorIds);
            setConflict(null);
          }}
        />
      )}
      <form className="card" onSubmit={save} noValidate>
        <Field label="Name" hint={`(required, up to ${LIMITS.processName} characters)`} error={fieldErrors.name} htmlFor="name">
          <input id="name" type="text" value={name} onChange={(e) => setName(e.target.value)} />
        </Field>
        <Field
          label="Description"
          hint={`(optional, up to ${LIMITS.processDescription} characters)`}
          error={fieldErrors.description}
          htmlFor="description"
        >
          <textarea id="description" value={description} onChange={(e) => setDescription(e.target.value)} />
        </Field>
        <Field label="Actors involved" hint="(choose at least one)" error={fieldErrors.actorIds}>
          <div className="checks">
            {actors.length === 0 && (
              <div className="muted">
                There are no actors yet. <a href="#/actors/new">Add an actor</a> first.
              </div>
            )}
            {actors.map((a) => (
              <label key={a.id}>
                <input type="checkbox" checked={actorIds.includes(a.id)} onChange={() => toggle(a.id)} /> {a.name}
              </label>
            ))}
          </div>
        </Field>
        {!isNew && (
          <Field label="Requirements belonging to this process">
            {detail!.requirements.length === 0 ? (
              <div className="muted">None</div>
            ) : (
              <ul>
                {detail!.requirements.map((r) => (
                  <li key={r.reference}>
                    <a href={`#/requirements/${r.reference}`}>
                      <span className="ref">{r.reference}</span> {r.title}
                    </a>
                  </li>
                ))}
              </ul>
            )}
          </Field>
        )}
        <div className="actions">
          <button className="primary" type="submit" disabled={busy}>
            {isNew ? "Add process" : "Save"}
          </button>
          <button type="button" onClick={() => go("processes")} disabled={busy}>
            Cancel
          </button>
          {!isNew && (
            <>
              <div style={{ flex: 1 }} />
              <button type="button" className="danger" onClick={remove} disabled={busy}>
                Remove process
              </button>
            </>
          )}
        </div>
      </form>
    </>
  );
}
