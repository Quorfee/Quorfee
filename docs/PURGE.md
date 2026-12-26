# Purging something revealed in Quorfee's own repository

- **Status:** Proposed. It takes effect when the owner approves the pull request that adds it (needs owner approval: yes).
- **Feature / Task:** M2-09 / M2-09.T4 (Quorfee/Quorfee#286)
- **Implements:** [M2-09.R4](../backlog/features/M2-09.md#m2-09r4-quorfees-own-repository-has-a-purge-procedure)
- **Drafted by:** an AI agent session, acting for the security officer role (`review-security`)
- **Layer:** Quorfee project. This is for Quorfee's own repository and its issues, which are public on GitHub. It is not how a suite built with Quorfee purges: that is the core's job, through a gated Change ([M2-09.R1](../backlog/features/M2-09.md#m2-09r1-revealed-information-can-be-purged-from-everything-the-suite-holds-history-included), [ADR 0013](../decisions/0013-purging-recorded-history.md)).
- **Related:** [CONTRIBUTING.md](../CONTRIBUTING.md) (Security), [SECURITY_MANAGEMENT.md](../SECURITY_MANAGEMENT.md), [PRIVACY.md](PRIVACY.md)

Sometimes something is written into Quorfee's repository, or into one of its issues, pull requests or comments, that should never have been: a credential, someone's personal details, or confidential news. Quorfee's repository is public, so anyone can read it, and copies may already exist. These are the steps to take, in order. Where a step uses a GitHub feature, it names it, because GitHub is where Quorfee's own repository is hosted.

## If you're not the owner: tell the owner, and quote nothing

If you see, or suspect, something revealed by accident, whether you are a person or an AI agent session:

1. **Don't repeat it anywhere.** Never quote it, or describe it closely enough to find, in an issue, a pull request, a comment, a commit message, a branch name, a file, or a chat that others can read.
2. **Tell the owner privately.** Use GitHub's private vulnerability reporting on the repository's Security tab ("Report a vulnerability"). An agent session tells the person it works for, in its own session, and points to where the text is (file and line, or issue number) without quoting it.
3. **Don't try to fix it yourself** with a new commit or an edit. A commit that removes it still leaves it in history, and the commit's own message and diff draw attention to it. The owner decides what is done, by following the steps below.

## If you're the owner: the steps, in order

Work through every step, even when one seems enough. Keep a private note, outside the repository, of where you found it and what you did. You will need it for step 7, and it must never be committed.

### 1. Stop it spreading

- Where it is in an issue, a pull request or a comment, edit the text out at once. The edit history still shows it (step 4), but the page no longer does.
- Where a conversation is attracting attention, lock it.
- Don't merge, rebase or tag anything on top of the commits that hold it until step 3 is done.
- Ask anyone you know has read it, including contributors and reviewers, not to pass it on.

### 2. Replace any credential

If it is a credential (a password, a token, a key or a connection string), revoke it or rotate it now, before anything else. A purge never makes a credential safe again: assume someone has already copied it. Check where it was used for anything you didn't do. Once it can no longer be used, purging it is tidying, not protection.

### 3. Purge it from the files and their history

Follow GitHub's guide, [Removing sensitive data from a repository](https://docs.github.com/en/authentication/keeping-your-account-and-data-secure/removing-sensitive-data-from-a-repository), which uses `git-filter-repo` with `--sensitive-data-removal`. In short:

1. Take a fresh clone of the whole repository.
2. Put each text to remove on a line of a file **outside the clone**, never in it, and rewrite every branch and tag with both `--replace-text` and `--replace-message` pointing at that file. `--replace-text` changes only files: without `--replace-message`, the text stays in any commit or tag message that holds it. Where a file name or a folder name itself reveals something, also remove or rename that path in history (`--invert-paths --path ...`, or `--path-rename`). Write each text as every way it was written, such as wrapped across a line, and as it appears escaped in a quoted value (`\"` for a double quote).
3. Check the rewrite, reading the texts from the same file so they never go on a command line:
   - files at every commit: `git grep -F -f <file> $(git rev-list --all)`;
   - commit and tag messages: `git log --all --format=%B | grep -F -f <file>` and `git for-each-ref --format='%(contents)' refs/tags | grep -F -f <file>`;
   - branch and tag names: `git for-each-ref --format='%(refname)' | grep -F -f <file>`.

   Each should find nothing. `git log -S` alone isn't enough: it searches file changes, not messages. If anything is left, throw the clone away and start again. Expect the rewrite to touch more commits than held the text: `git-filter-repo` drops signatures, so every signed commit is rewritten, and so is everything after it. On Quorfee's own repository, where almost every commit is signed, that is nearly all of history, every branch included. That is expected, not a reason to start again; a count of affected pull requests far beyond what held the text is only a sign of something wrong when few commits are signed.
4. Force-push everything, as the guide says. Branch protection may need to be off for the push; turn it back on straight afterwards. Pushes to pull request references fail, because GitHub keeps them read-only; step 5 covers them.
5. Delete the file of texts.

Then tell every contributor to delete their clone and take a fresh one, or clean it as the guide describes, and to rebase, never merge, any branch made before the rewrite. A merge from an old clone brings the text back.

### 4. Purge it from issues, pull requests and their edit history

- **Comments, and issue and pull request descriptions:** after editing the text out (step 1), open each one's edit history ("edited"), and delete every revision that shows the text ("Delete revision from history", [Tracking changes in a comment](https://docs.github.com/en/communities/moderating-comments-and-conversations/tracking-changes-in-a-comment)). The original version can't always be deleted this way.
- **An issue whose original text, or title, holds it:** delete the issue. The owner can.
- **A pull request whose original text, title, branch name or commits hold it:** a pull request can't be deleted from the repository's settings. Edit what can be edited, and include it in step 5.
- Check the titles of issues and pull requests, branch names, release notes, tags, discussions and the wiki too, where they exist.

### 5. Ask GitHub to remove what only it can

Contact GitHub Support, as the guide in step 3 describes, to remove cached views of the old commits, references held by pull requests, the original versions of descriptions and comments that couldn't be deleted, and any pull request that holds the text. Give them the repository, the number of affected pull requests, the first changed commits from `git-filter-repo`'s output, and the kind of information and why it must go. **Never send them the text itself.**

For forks: GitHub doesn't remove a fork's copy. Ask each fork's owner to delete the fork, or to clean it as in step 3.

### 6. Deal with what can't be reached

Some copies can't be purged by anyone but whoever holds them. Consider each, and do what can be done:

- **Clones, forks and downloads** made before the purge, including release archives and anything a search engine or archive site has taken a copy of. Ask for them to be deleted, or ask the site to remove its copy.
- **AI tools.** If the text was in a conversation with an AI provider, for example in an agent session working on the repository, delete that conversation where the provider allows, and check what the provider keeps under its terms.
- **People.** Whoever has read it knows it. For confidential news, tell whoever needs to know before they hear it some other way. For someone's personal details, consider whether they, or a regulator, must be told under privacy law.

### 7. Record that a purge happened, without repeating what it removed

Once the purge is done, record it as a Change in [changes/](../changes/), through a pull request, like any other Change to Quorfee's own suite. The record says:

- what kind of information it was, in the words of whoever asked, such as "a token for a test account" or "personal details of a contributor";
- where it was: file paths after the purge, and issue and pull request numbers;
- who asked for the purge, who approved it, when, and why;
- the places in step 6 it couldn't reach, and what was done about each.

It **never** holds the text, any part of it, or anything it could be worked out from. That includes a hash of it, and the identifiers of the commits that held it, which are themselves hashes over content that held it. The record's title and file name are as plain as its body: "Purge information revealed by accident", not what was revealed. The pull request that adds it, and its commit message, follow the same rule.

Before you open that pull request, search the new record, its title and the pull request's text for the text once more.

## Decisions made beyond the requirements

Recorded so the next change reads them rather than re-deciding them ([CONSISTENCY.md](../CONSISTENCY.md)):

1. **It lives in `docs/`**, beside [PRIVACY.md](PRIVACY.md), because it is about Quorfee's own repository, not a contract, and [AGENTS.md](../AGENTS.md) and [CONTRIBUTING.md](../CONTRIBUTING.md) point to it, so people and agent sessions find it.
2. **It names GitHub and `git-filter-repo`**, because they are what Quorfee's own repository uses, and the steps must be followable as written (M2-09.V4). This is the Quorfee project layer, where Quorfee's own hosting is a fact, not a requirement ([LAYERS.md](../LAYERS.md)).
3. **It points to GitHub's own guides rather than copying their commands in full**, so the steps keep up as GitHub's change, and repeats only what Quorfee adds: the order, what never to quote, and the record.
4. **Commit identifiers never go in the record**, for the same reason the core salts its hashes ([ADR 0013](../decisions/0013-purging-recorded-history.md)): a hash over content that held the text lets anyone test a guess at it.
5. **The check reads the texts from the file, never the command line, and searches messages and names as well as files**, since `--replace-text` and `git log -S` reach only files (the independent walk of M2-09.V4, 26 December 2026). A text on a command line lands in the shell's history.
