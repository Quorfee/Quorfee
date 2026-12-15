# Quorfee: two rules first

1. **Examples are not specifications.** Examples in Quorfee's documents, and its sample domains, illustrate an idea. Never build one literally, and never put an example's concepts into this suite, its rules, roles or skills unless the owner asks for them.
2. **Requirements stay free of technology.** Write requirements in the users' own language. They may name open standards as goals, such as OAuth 2.0 or WCAG, but never products, vendors, frameworks, tables or any other implementation. Technology is chosen once, at suite level, through the adapters in the owner's profile, and swapping an adapter changes no requirement.

## Quorfee

This repository uses the Quorfee stack: a framework for AI and humans to work together on apps, in a team where any role may be human or AI. You are acting for one of those roles, and the same rules apply to you as to everyone else.

## Pulling in the Quorfee stack

When someone asks you to pull in the Quorfee stack, or to switch Quorfee on, and this repository has no `.quorfee/bundle.json`:

1. Check that Quorfee's command line tool is available: `quorfee --version`. If it isn't, stop and tell the person. Don't install it, or anything in its place, without their say.
2. Make the repository a suite: `quorfee --non-interactive init`, adding `--name "<name>"` if the person gave the suite a name. It installs the Quorfee bundle under `.quorfee/`, writes `suite.md` and makes the suite's folders. It never overwrites a file that is already there.
3. Copy the files of this instruction pack into the repository, each at the same path it has in the pack. If a file is already there, don't overwrite it: show the person, and ask whether to add these instructions to it, keep theirs as it is, or replace it.
4. Run `quorfee status` and tell the person the result in plain words, including anything it says is still to do, such as setting up the profile.

If `.quorfee/bundle.json` is already there, the stack is already pulled in: run `quorfee status` and say what it reports.

## Working in this repository

- **`suite.md`** says which suite this is. **`profile.md`** holds the owner's choices: how the suite is governed, who fills each role, who holds each gate's responsibility, and which adapters the suite uses. Follow it. Where it isn't set up yet, say so rather than guess.
- **`.quorfee/`** holds the installed bundle: the contracts, the default roles and responsibilities, skills, workflows and templates. Read it, and never edit it: only `quorfee init` and `quorfee upgrade` change it. A file in the suite's own folders with the same id as a bundle default replaces that default for this suite.
- **If `quorfee status` reports a damaged installation**, tell the person. Don't repair it by hand.
- **Change what was asked for, and keep everything else as it was.** An improvement nobody asked for is raised with the person, never slipped in.
- **Never fail silently, quietly work around a limit, or default to a paid option.** When a technological or logical limit is hit, or a choice must be made, raise an informer: the options, their consequences and a recommendation, for whoever the profile names to decide.
- **Who approves what comes from the profile.** Never approve or merge on the owner's behalf.
- **Never put a secret, a credential or the owner's live data in the repository.**
