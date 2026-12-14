# Acceptance tests: Business Analysis Workbook (spike slice)

> Domain tests for the M0-05 feasibility spike, written against [the requirements slice](../requirements/REQUIREMENTS.md). They say nothing about either stack. Each stack's thin test adapter (M0-05.T2) turns these steps into actions on that app.

## Conventions

- Each test starts with an app that holds no data, unless it says otherwise.
- "Ana" and "Ben" are two people using the app. Each gives their name when they start.
- "Is refused" means: nothing is saved, and the person is told which detail is wrong (RULE-1). A test passes on any plain wording that names the right detail and problem.
- "Covers" names the part of the requirements a test checks.

## Actors and processes

**AT-01: Add an actor**
Covers: Actor
- Given Ana is using the app
- When she adds an actor named "Customer" with the description "Buys from us"
- Then the actors list shows "Customer", involved in 0 processes

**AT-02: An actor's name is required and unique**
Covers: Actor, RULE-1
- Given an actor named "Customer"
- When Ana adds an actor with no name
- Then it is refused because the name is required
- When Ana adds an actor named "customer"
- Then it is refused because the name is already used
- When Ana adds an actor whose name is 81 characters long
- Then it is refused because the name is too long
- And the actors list still holds only "Customer"

**AT-03: A process involves several actors, and an actor several processes**
Covers: Process, Actor
- Given actors "Customer", "Finance team" and "Manager"
- When Ana adds a process "Approve an expense claim" involving "Finance team" and "Manager"
- And she adds a process "Pay a supplier" involving "Finance team"
- Then the processes list shows "Approve an expense claim" with "Finance team" and "Manager", and "Pay a supplier" with "Finance team"
- And the actors list shows "Finance team" involved in 2 processes, "Manager" in 1 and "Customer" in 0

**AT-04: A process must involve at least one actor**
Covers: Process, RULE-1
- Given an actor "Manager"
- When Ana adds a process "Close the month" involving no actors
- Then it is refused because at least one actor is needed
- Given a process "Approve an expense claim" involving only "Manager"
- When Ana removes "Manager" from it and saves
- Then it is refused because at least one actor is needed
- And "Approve an expense claim" still involves "Manager"

**AT-05: An actor in use can't be removed**
Covers: RULE-2
- Given a process "Approve an expense claim" involving "Manager"
- When Ana removes the actor "Manager"
- Then it is refused, and she is told "Approve an expense claim" involves it
- When she changes the process to involve a different actor instead, and removes "Manager" again
- Then "Manager" is removed

**AT-06: A process with requirements can't be removed; one without can**
Covers: RULE-3, RULE-4
- Given processes "Approve an expense claim" and "Pay a supplier", both involving "Finance team"
- And requirement REQ-1 belongs to "Approve an expense claim"
- When Ana removes "Approve an expense claim"
- Then it is refused, and she is told REQ-1 belongs to it
- When Ana removes "Pay a supplier"
- Then it is removed
- And the actor "Finance team" is still there, involved in 1 process

## Requirements

**AT-07: Create a requirement**
Covers: Requirement, Change record, RULE-5
- Given Ana is using the app
- When she creates a requirement titled "Claims over 500 need a second approver" with a statement, leaving priority and status as they are
- Then it has the reference REQ-1, priority Should and status Draft
- And its change history has one entry: created, by Ana

**AT-08: References go up by one and are never reused**
Covers: Requirement
- When Ana creates three requirements
- Then they have the references REQ-1, REQ-2 and REQ-3
- When she sets REQ-3 to Rejected and creates another requirement
- Then the new one has the reference REQ-4
- And nobody can change a requirement's reference

**AT-09: A requirement's title and statement are checked**
Covers: Requirement, RULE-1
- When Ana creates a requirement with no title
- Then it is refused because the title is required
- When she creates one with a title of 101 characters
- Then it is refused because the title is too long
- When she creates one with a title but no statement
- Then it is refused because the statement is required
- And no requirement exists, and the next requirement created is REQ-1

**AT-23: A requirement can give its rationale**
Covers: Requirement, Change record, RULE-5
- When Ana creates a requirement with no rationale
- Then it is created, with no rationale
- When she sets its rationale to "Auditors asked for it" and saves
- Then the requirement shows that rationale
- And its change history, newest first, starts with one entry by Ana listing rationale (none) → "Auditors asked for it"
- When she sets a rationale of 1001 characters
- Then it is refused because the rationale is too long

**AT-10: Priority and status take only their listed values**
Covers: Requirement, RULE-1
- Given requirement REQ-1
- When Ana sets its priority to anything other than Must, Should, Could or Won't
- Then it is refused because the priority isn't allowed
- When she sets its status to anything other than Draft, Proposed, Accepted or Rejected
- Then it is refused because the status isn't allowed

**AT-11: A refused save keeps the person's typing**
Covers: Requirement screen, RULE-1
- Given Ana is in the requirement screen for a new requirement
- When she types a statement, leaves the title blank and saves
- Then the save is refused, the problem is shown beside the title, and her statement is still there to correct

**AT-12: Every saved change is recorded, once per save**
Covers: Change record, RULE-5
- Given requirement REQ-1, created by Ana, with priority Should and status Draft
- When Ben changes its priority to Must and its status to Proposed in one save
- Then its change history, newest first, is: one entry by Ben listing priority Should → Must and status Draft → Proposed; then the creation by Ana
- When Ben saves REQ-1 again without changing anything
- Then the change history is unchanged

**AT-13: Changing a requirement's process is recorded**
Covers: Change record, Requirement
- Given processes "Approve an expense claim" and "Pay a supplier", and REQ-1 belonging to no process
- When Ana sets REQ-1's process to "Approve an expense claim", then to "Pay a supplier", then back to none
- Then the change history shows three changes of process: none → "Approve an expense claim", "Approve an expense claim" → "Pay a supplier", "Pay a supplier" → none

**AT-14: Discussion on a requirement**
Covers: Comment, RULE-6
- Given requirement REQ-1
- When Ana comments "Is 500 before or after tax?" and then Ben comments "After tax"
- Then REQ-1's discussion shows Ana's comment then Ben's, each with its author and when it was written
- And REQ-1's change history is unchanged
- And neither comment can be edited or removed

**AT-15: A comment must have text**
Covers: Comment, RULE-1
- Given requirement REQ-1
- When Ana adds a comment with no text
- Then it is refused because the text is required
- When she adds a comment of 2001 characters
- Then it is refused because the text is too long

**AT-16: Requirements can't be deleted**
Covers: Requirement
- Given requirement REQ-1
- Then there is no way to delete it, and setting it to Rejected keeps it in the requirements list

## Requirements list

**AT-17: The list shows each requirement's key details**
Covers: Requirements list
- Given REQ-1 "Claims over 500 need a second approver" (Must, Proposed) belonging to "Approve an expense claim", and REQ-2 "Suppliers are paid within 30 days" (Could, Draft) belonging to no process
- Then the requirements list shows REQ-1 with its title, Must, Proposed and "Approve an expense claim", and REQ-2 with its title, Could, Draft and no process

**AT-18: Search and filter the list**
Covers: Requirements list
- Given REQ-1 titled "Claims over 500 need a second approver" (Proposed), REQ-2 titled "Suppliers are paid on time" whose statement mentions "approver" (Draft), and REQ-3 titled "Monthly report" (Proposed)
- When Ana searches for "APPROVER"
- Then the list shows REQ-1 and REQ-2 only
- When she clears the search and shows only Proposed
- Then the list shows REQ-1 and REQ-3 only
- When she searches for "approver" and shows only Proposed
- Then the list shows REQ-1 only

## Needs that aren't about one feature

**AT-19: Two people change different things at the same time**
Covers: NEED-1
- Given REQ-1 and REQ-2, and Ana and Ben each have one open
- When Ana changes REQ-1's title and Ben changes REQ-2's title, and both save at the same moment
- Then both changes are kept, and each has its own change record

**AT-20: Two people change the same thing at the same time**
Covers: NEED-2
- Given REQ-1 with priority Should, and Ana and Ben both have it open
- When Ana changes its priority to Must and saves
- And then Ben, still looking at priority Should, changes its title and saves
- Then Ben's save is refused, and he is told someone else changed REQ-1 first
- And Ben is shown REQ-1 as it is now, with priority Must
- And REQ-1 keeps Ana's change, with one change record for it
- When Ben makes his title change again and saves
- Then REQ-1 has Ana's priority and Ben's title, with one change record for each

**AT-21: Data survives a restart**
Covers: NEED-3
- Given actors, processes, requirements, comments and change history created as in AT-03, AT-12 and AT-14
- When the app is stopped and started again
- Then everything is still there, exactly as it was, and the next requirement created gets the next reference

**AT-22: Data survives an upgrade**
Covers: NEED-4
- Given an app holding the data from AT-21
- When the app is upgraded to a new version of these requirements
- Then everything that was there before is still there
- And every test above still passes, except where the new version of the requirements changes what it checks
