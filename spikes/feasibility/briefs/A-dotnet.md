# Stack brief A: .NET

> For the M0-05 feasibility spike. Reference technology profile A, the owner's test choice, not a Quorfee default. This brief says **how to build**. It doesn't add, remove or change any requirement: if it seems to, the requirements win, and the conflict is recorded as a finding.

## What to build

The app described in [the requirements slice](../requirements/REQUIREMENTS.md), in `spikes/feasibility/apps/a-dotnet/`. It runs on one machine, for local testing only.

## Technology

| Concern | Use |
|---|---|
| Runtime and language | .NET, current long-term support release; C# |
| Web host | ASP.NET Core |
| Screens | Blazor (a Blazor Web App with interactive server rendering) |
| Data access | Entity Framework Core |
| Data storage | SQLite, a single database file |
| Upgrades | Entity Framework Core migrations, applied automatically when the app starts |

Use the usual means these technologies offer for anything the requirements need. Don't add other libraries unless the requirements can't be met without one, and record why.

## Running it

- `dotnet run` from the app folder starts it at `http://localhost:5100`.
- The folder holding the database file is read from the environment variable `QF_SPIKE_DATA_DIR`, defaulting to `./data`. Pointing it at an empty folder starts the app with no data.
- No containers, cloud services or deployment.

## Testing hook

Alongside the screens, expose an HTTP API with JSON bodies, under `/api`, offering every action the screens offer, including giving the person's name. It's how the test adapter drives the app. Document it briefly in the app's `README.md`.

## Recording decisions

Write every decision you make that the requirements don't settle in `DECISIONS.md` in the app folder, in two sections:

- **What users see and do:** layout, wording, navigation, defaults, ordering. In technology-free terms.
- **Technology:** choices about this stack.

Read `DECISIONS.md` first if it already exists, and keep to it unless the requirements now say otherwise.
