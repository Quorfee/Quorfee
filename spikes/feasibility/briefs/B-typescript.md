# Stack brief B: TypeScript

> For the M0-05 feasibility spike. Reference technology profile B, the owner's test choice, not a Quorfee default. This brief says **how to build**. It doesn't add, remove or change any requirement: if it seems to, the requirements win, and the conflict is recorded as a finding.

## What to build

The app described in [the requirements slice](../requirements/REQUIREMENTS.md), in `spikes/feasibility/apps/b-typescript/`. It runs on one machine, for local testing only.

## Technology

| Concern | Use |
|---|---|
| Runtime and language | Node.js, current long-term support release; TypeScript throughout |
| Server | A Node.js server, in TypeScript |
| Screens | React, served by the same app |
| Data storage | JSON files on disk. No database. |
| Upgrades | The stored data carries a version number. When the app starts, it brings data from any older version up to date. |

Use the usual means these technologies offer for anything the requirements need. Don't add other libraries unless the requirements can't be met without one, and record why.

## Running it

- `npm install`, then `npm start` from the app folder, starts it at `http://localhost:5200`.
- The folder holding the data files is read from the environment variable `QF_SPIKE_DATA_DIR`, defaulting to `./data`. Pointing it at an empty folder starts the app with no data.
- No containers, cloud services or deployment.

## Testing hook

Alongside the screens, expose an HTTP API with JSON bodies, under `/api`, offering every action the screens offer, including giving the person's name. It's how the test adapter drives the app. Document it briefly in the app's `README.md`.

## Recording decisions

Write every decision you make that the requirements don't settle in `DECISIONS.md` in the app folder, in two sections:

- **What users see and do:** layout, wording, navigation, defaults, ordering. In technology-free terms.
- **Technology:** choices about this stack.

Read `DECISIONS.md` first if it already exists, and keep to it unless the requirements now say otherwise.
