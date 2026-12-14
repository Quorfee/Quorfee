import React, { useState } from "react";
import { createRoot } from "react-dom/client";
import { LIMITS } from "../shared/types.js";
import { api, ApiFailure, setStoredName, storedName } from "./api.js";
import { ActorList, ActorScreen, ProcessList, ProcessScreen } from "./actorsProcesses.js";
import { Field, go, messageOf, useRoute } from "./common.js";
import { RequirementList, RequirementScreen } from "./requirements.js";

function NameScreen({ onDone }: { onDone: (name: string) => void }) {
  const [name, setName] = useState(storedName() ?? "");
  const [error, setError] = useState<string | null>(null);
  async function submit(e: React.FormEvent) {
    e.preventDefault();
    try {
      const r = await api<{ name: string }>("POST", "/session", { name });
      setStoredName(r.name);
      onDone(r.name);
    } catch (err) {
      setError(err instanceof ApiFailure && err.body.fieldErrors?.name ? err.body.fieldErrors.name : messageOf(err));
    }
  }
  return (
    <form className="card welcome" onSubmit={submit} noValidate>
      <h2>Welcome to the Business Analysis Workbook</h2>
      <p>Please tell us your name. It is shown as the author of your comments and changes.</p>
      <Field label="Your name" hint={`(up to ${LIMITS.personName} characters)`} error={error ?? undefined} htmlFor="person">
        <input id="person" type="text" autoFocus value={name} onChange={(e) => setName(e.target.value)} />
      </Field>
      <button className="primary" type="submit">
        Start
      </button>
    </form>
  );
}

function App() {
  const [name, setName] = useState<string | null>(storedName());
  const route = useRoute();

  if (!name) {
    return (
      <main>
        <NameScreen onDone={setName} />
      </main>
    );
  }

  const [section = "requirements", sub] = route;
  const idOrNew = (s: string | undefined) => (s === undefined || s === "new" ? null : Number(s));

  let page: React.ReactNode;
  if (section === "actors") page = sub ? <ActorScreen key={sub} id={idOrNew(sub)} /> : <ActorList />;
  else if (section === "processes") page = sub ? <ProcessScreen key={sub} id={idOrNew(sub)} /> : <ProcessList />;
  else page = sub ? <RequirementScreen key={sub} reference={sub === "new" ? null : sub} /> : <RequirementList />;

  const nav = (to: string, label: string) => (
    <a href={`#/${to}`} className={section === to || (to === "requirements" && !["actors", "processes"].includes(section)) ? "active" : ""}>
      {label}
    </a>
  );

  return (
    <>
      <header className="top">
        <h1>Business Analysis Workbook</h1>
        <nav>
          {nav("requirements", "Requirements")}
          {nav("processes", "Processes")}
          {nav("actors", "Actors")}
        </nav>
        <div className="who">
          Working as <strong>{name}</strong>
          <button
            type="button"
            onClick={() => {
              setStoredName(null);
              setName(null);
              go("requirements");
            }}
          >
            Change name
          </button>
        </div>
      </header>
      <main>{page}</main>
    </>
  );
}

createRoot(document.getElementById("root")!).render(<App />);
