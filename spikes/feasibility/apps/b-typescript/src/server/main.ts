// HTTP server: the /api JSON interface plus the React screens.

import http from "node:http";
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { Store } from "./store.js";
import { AppError, Workbook } from "./domain.js";

const PORT = Number(process.env.PORT ?? 5200);
const DATA_DIR = path.resolve(process.env.QF_SPIKE_DATA_DIR || "./data");
const here = path.dirname(fileURLToPath(import.meta.url));
const APP_ROOT = path.resolve(here, "../../..");
const STATIC_DIRS = [path.join(APP_ROOT, "public"), path.join(APP_ROOT, "dist/client")];
const NAME_HEADER = "x-user-name";
const MAX_BODY = 1_000_000;

const store = new Store(DATA_DIR);
const workbook = new Workbook(store);

// ---------- helpers ----------

function send(res: http.ServerResponse, status: number, body?: unknown): void {
  if (body === undefined) {
    res.writeHead(status).end();
    return;
  }
  const json = JSON.stringify(body);
  res.writeHead(status, { "content-type": "application/json; charset=utf-8", "cache-control": "no-store" });
  res.end(json);
}

async function readBody(req: http.IncomingMessage): Promise<Record<string, unknown>> {
  const chunks: Buffer[] = [];
  let size = 0;
  for await (const chunk of req) {
    size += (chunk as Buffer).length;
    if (size > MAX_BODY) throw new AppError(413, { error: "bad_request", message: "The request is too large." });
    chunks.push(chunk as Buffer);
  }
  const raw = Buffer.concat(chunks).toString("utf8").trim();
  if (!raw) return {};
  let parsed: unknown;
  try {
    parsed = JSON.parse(raw);
  } catch {
    throw new AppError(400, { error: "bad_request", message: "The request body is not valid JSON." });
  }
  if (typeof parsed !== "object" || parsed === null || Array.isArray(parsed)) {
    throw new AppError(400, { error: "bad_request", message: "The request body must be a JSON object." });
  }
  return parsed as Record<string, unknown>;
}

/** The name of the person making a change, from the X-User-Name header (percent-encoded UTF-8). */
function personOf(req: http.IncomingMessage): string {
  const raw = req.headers[NAME_HEADER];
  let value = Array.isArray(raw) ? raw[0] : raw;
  if (value) {
    try {
      value = decodeURIComponent(value);
    } catch {
      /* use as sent */
    }
  }
  if (!value || !value.trim()) {
    throw new AppError(401, {
      error: "no_name",
      message: "Tell the app your name first: send it in the X-User-Name header.",
    });
  }
  return Workbook.checkPersonName(value);
}

function idParam(s: string): number {
  if (!/^\d+$/.test(s)) throw new AppError(404, { error: "not_found", message: `"${s}" is not a valid id.` });
  return Number(s);
}

function versionParam(url: URL, body: Record<string, unknown>): number | null {
  const v = url.searchParams.get("version") ?? body.version;
  if (v === undefined || v === null || v === "") return null;
  const n = Number(v);
  if (!Number.isInteger(n)) throw new AppError(400, { error: "bad_request", message: "version must be a whole number." });
  return n;
}

// ---------- API routes ----------

async function handleApi(req: http.IncomingMessage, res: http.ServerResponse, url: URL): Promise<void> {
  const parts = url.pathname.replace(/\/+$/, "").split("/").slice(2).map(decodeURIComponent); // after /api
  const method = req.method ?? "GET";
  const body = method === "GET" || method === "HEAD" ? {} : await readBody(req);
  const [resource, id, sub] = parts;

  const route = `${method} ${resource ?? ""}${id !== undefined ? "/:id" : ""}${sub !== undefined ? `/${sub}` : ""}`;

  switch (route) {
    case "POST session": {
      const name = Workbook.checkPersonName(body.name);
      return send(res, 200, { name, header: "X-User-Name", headerValue: encodeURIComponent(name) });
    }
    case "GET session": {
      const raw = req.headers[NAME_HEADER];
      if (!raw) return send(res, 200, { name: null });
      return send(res, 200, { name: personOf(req) });
    }

    case "GET actors":
      return send(res, 200, workbook.listActors());
    case "POST actors":
      personOf(req);
      return send(res, 201, workbook.createActor(body));
    case "GET actors/:id":
      return send(res, 200, workbook.getActor(idParam(id!)));
    case "PUT actors/:id":
      personOf(req);
      return send(res, 200, workbook.updateActor(idParam(id!), body));
    case "DELETE actors/:id":
      personOf(req);
      workbook.deleteActor(idParam(id!), versionParam(url, body));
      return send(res, 204);

    case "GET processes":
      return send(res, 200, workbook.listProcesses());
    case "POST processes":
      personOf(req);
      return send(res, 201, workbook.createProcess(body));
    case "GET processes/:id":
      return send(res, 200, workbook.getProcess(idParam(id!)));
    case "PUT processes/:id":
      personOf(req);
      return send(res, 200, workbook.updateProcess(idParam(id!), body));
    case "DELETE processes/:id":
      personOf(req);
      workbook.deleteProcess(idParam(id!), versionParam(url, body));
      return send(res, 204);

    case "GET requirements":
      return send(
        res,
        200,
        workbook.listRequirements({
          search: url.searchParams.get("search") ?? undefined,
          status: url.searchParams.get("status") ?? undefined,
        }),
      );
    case "POST requirements":
      return send(res, 201, workbook.createRequirement(body, personOf(req)));
    case "GET requirements/:id":
      return send(res, 200, workbook.getRequirement(id!));
    case "PUT requirements/:id":
      return send(res, 200, workbook.updateRequirement(id!, body, personOf(req)));
    case "GET requirements/:id/comments":
      return send(res, 200, workbook.getRequirement(id!).comments);
    case "POST requirements/:id/comments":
      return send(res, 201, workbook.addComment(id!, body, personOf(req)));
    case "GET requirements/:id/history":
      return send(res, 200, workbook.getRequirement(id!).history);
  }
  throw new AppError(404, { error: "not_found", message: `There is no API action ${method} ${url.pathname}.` });
}

// ---------- static files (the screens) ----------

const TYPES: Record<string, string> = {
  ".html": "text/html; charset=utf-8",
  ".js": "text/javascript; charset=utf-8",
  ".css": "text/css; charset=utf-8",
  ".map": "application/json",
  ".svg": "image/svg+xml",
};

function serveStatic(res: http.ServerResponse, url: URL): void {
  const rel = path.normalize(decodeURIComponent(url.pathname)).replace(/^([/\\])+/, "");
  for (const dir of STATIC_DIRS) {
    const file = path.join(dir, rel);
    if (!file.startsWith(dir)) break;
    if (rel && fs.existsSync(file) && fs.statSync(file).isFile()) {
      res.writeHead(200, { "content-type": TYPES[path.extname(file)] ?? "application/octet-stream" });
      fs.createReadStream(file).pipe(res);
      return;
    }
  }
  // Single-page app: anything else gets the page itself.
  res.writeHead(200, { "content-type": TYPES[".html"], "cache-control": "no-store" });
  fs.createReadStream(path.join(APP_ROOT, "public", "index.html")).pipe(res);
}

// ---------- server ----------

const server = http.createServer(async (req, res) => {
  const url = new URL(req.url ?? "/", "http://localhost");
  try {
    if (url.pathname === "/api" || url.pathname.startsWith("/api/")) {
      await handleApi(req, res, url);
    } else {
      serveStatic(res, url);
    }
  } catch (err) {
    if (err instanceof AppError) {
      send(res, err.httpStatus, err.body);
    } else {
      console.error(err);
      send(res, 500, { error: "bad_request", message: "Something went wrong in the app; nothing was saved." });
    }
  }
});

server.listen(PORT, () => {
  console.log(`Business Analysis Workbook running at http://localhost:${PORT}`);
  console.log(`Data file: ${store.filePath}`);
});

for (const sig of ["SIGINT", "SIGTERM"] as const) {
  process.on(sig, () => {
    server.close();
    process.exit(0);
  });
}
