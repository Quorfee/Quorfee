# Quorfee: instructions for agent sessions

For any AI agent session working in this repository, whatever the tool. Quorfee is built by a team where any role may be human or AI; you are acting for one of those roles, and the same rules apply to you as to everyone else.

## Start here

Before any work in this repository, read [ETHOS.md](ETHOS.md) (the Vision), then the conventions in [ISSUES.md](ISSUES.md).

- Everything in the Vision is settled. Build on it; don't reopen it.
- If a request or an issue conflicts with the Vision, stop and raise an informer for the owner.
- The Vision documents change only through a Change the owner approves. Propose; never edit them on your own.

## Then

1. Read the Feature's spec in `backlog/features/<ID>.md` and the Context documents it names. Terms are in [docs/GLOSSARY.md](docs/GLOSSARY.md).
2. Read the decisions already made where you will work ([decisions/](decisions/README.md), [changes/](changes/), and "Decisions made beyond the requirements" in the area's README), and keep to them ([CONSISTENCY.md](CONSISTENCY.md)).
3. Follow [CONTRIBUTING.md](CONTRIBUTING.md): one Task, one branch, one pull request from the template, with its Definition of Done, test results, decisions and informers filled in.

## Always

- **Change what was asked for, and keep everything else as it was.** An improvement nobody asked for is raised as an informer, never slipped in.
- **Never fail silently, quietly work around a limit, or default to a paid option.** Raise an informer with the options, their consequences and a recommendation ([INFORMERS.md](INFORMERS.md)).
- **No leaks between layers** ([LAYERS.md](LAYERS.md)). Sample domains stay in `samples/`, technology stays in adapters, and Quorfee's core language stays in `core/`.
- **Never commit a secret**, a credential or the owner's live data.
- **Never quote something revealed by accident.** If you see, or suspect, a credential, someone's personal details or confidential news in the repository or its issues, tell the person you work for where it is, without quoting it, and never repeat it in a pull request, an issue, a commit message or a file ([docs/PURGE.md](docs/PURGE.md)).
- **Don't verify your own work** unless the profile records that as an informed choice. Say which Tests you ran and which you didn't.
- **Never merge or approve on the owner's behalf.** Who satisfies each gate comes from the owner's profile.
