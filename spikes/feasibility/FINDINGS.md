# Findings log

Running notes for the spike report (M0-05.T3). Each Task adds its own section. Facts only. Conclusions go in the report.

## T1: writing the slice, tests and briefs

### Where technology seemed to creep into the requirements

- **Testing needs a way in.** The domain tests need something to drive each app. Putting "the app offers an API" in the requirements would have named an implementation, so it went in both briefs as a testing hook instead. Open question for the report: is a test hook a requirement, a brief matter, or the test adapter's own business?
- **Concurrency.** NEED-1 and NEED-2 are written as what people experience ("the second save never quietly overwrites the first"), not as a mechanism. It was tempting to write "optimistic concurrency" or "locking". Neither was needed.
- **Upgrades.** NEED-4 says data survives an upgrade. How (migrations, versioned files) went in the briefs. The requirements don't say what happens to existing data that a tightened rule would now refuse. The change scenario in T2 will hit this, and it is a choice an informer should raise.
- **Lengths and case.** "At most 80 characters" and "ignoring upper and lower case" are user terms, but they map straight onto storage limits and collations. They stayed in because users would say them.
- **Dates and times.** "The date and time it was added" leaves time zone and precision open. AT-12, AT-13 and AT-20 depend on order, not exact times, so this is left for the apps to decide and record.

### Things the format had to express

- Detail tables with rules worked for single fields. Rules across things (RULE-2 to RULE-6) needed free text with ids.
- The many-to-many relationship (a process involves actors) needed a sentence of its own, outside the tables.
- System-written records (change history) needed a statement that people can't write or change them.
- Screens were described by what they show and allow. Layout, ordering of the list and default sort were deliberately not specified, so V3 can see what the apps decide on their own.

### Briefs

- The issue named every technology for profile A. For profile B it named Node.js, React and JSON files, leaving the server framework and build tooling to the generating agent, which records them in `DECISIONS.md`.
- Both briefs say "the requirements win" if a brief seems to change one.

### Test coverage

- Some screen behaviour isn't covered by tests driven through an API: cancel leaving a requirement as it was, starting a new requirement from the list, and opening a requirement from the list. AT-11 (a refused save keeps the typing) is a screen behaviour too, and needs the adapter to drive the screen, or to be checked by hand.
