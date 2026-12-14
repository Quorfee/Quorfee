# Requirements: Business Analysis Workbook (spike slice)

> Sample-domain test data for the M0-05 feasibility spike. Written by hand in an ad hoc format. This is not Quorfee's requirements language, which is designed later (M0-02, M4-01), and it is not Quorfee's own requirements.

## Purpose

A small team of business analysts keeps track of the **actors** in a business, the **processes** those actors take part in, and the **requirements** raised against them. They discuss each requirement and need to see how it has changed over time.

## People using the app

- Anyone using the app can do everything in it. Signing in and permissions are out of scope for this slice.
- When a person starts using the app, they give their name. That name is shown as the author of their comments and changes.

## Things the app keeps

### Actor

Someone or something that takes part in a business process, for example "Customer" or "Finance team".

| Detail | Rules |
|---|---|
| Name | Required. At most 80 characters. No two actors have the same name, ignoring upper and lower case. |
| Description | Optional. At most 1000 characters. |

### Process

A piece of work the business does, for example "Approve an expense claim".

| Detail | Rules |
|---|---|
| Name | Required. At most 100 characters. No two processes have the same name, ignoring upper and lower case. |
| Description | Optional. At most 2000 characters. |
| Actors involved | One or more actors. A process always involves at least one actor. |

A process involves one or more actors, and an actor can be involved in any number of processes.

### Requirement

Something the business needs, written as a statement.

| Detail | Rules |
|---|---|
| Reference | Given by the app when the requirement is created: `REQ-` followed by a number, starting at `REQ-1` and going up by one for each new requirement. A reference is never changed and never reused. Nobody can edit it. |
| Title | Required. At most 100 characters. |
| Statement | Required. At most 4000 characters. |
| Rationale | Optional. Why the business needs it. At most 1000 characters. |
| Priority | One of: Must, Should, Could, Won't. A new requirement is Should unless the person chooses otherwise. |
| Status | One of: Draft, Proposed, Accepted, Rejected. A new requirement is Draft. |
| Process | Optional. The one process this requirement belongs to, if any. |

Requirements are never deleted. A requirement that is no longer wanted is set to Rejected.

### Comment

Part of the discussion on one requirement.

| Detail | Rules |
|---|---|
| Text | Required. At most 2000 characters. |
| Author | The name of the person who wrote it. |
| Written at | The date and time it was added. |

Comments can't be edited or deleted once added.

### Change record

One entry in a requirement's change history.

| Detail | Rules |
|---|---|
| Changed by | The name of the person who made the change. |
| Changed at | The date and time of the change. |
| What changed | For a new requirement: that it was created. Otherwise, for each detail that changed (title, statement, rationale, priority, status or process): the detail, its value before and its value after. |

Change records are written by the app, never by a person, and can't be edited or deleted.

## Rules

- **RULE-1:** When something is refused, nothing is saved, and the person is told in plain words which detail is wrong and why.
- **RULE-2:** An actor can't be removed while any process involves it. The person is told which processes involve it.
- **RULE-3:** A process can be removed only if no requirement belongs to it. The person is told which requirements belong to it.
- **RULE-4:** Removing a process also removes which actors it involved. The actors themselves are kept.
- **RULE-5:** Every time a requirement is created or saved with a change, one change record is added for that save, listing every detail that changed. Saving with nothing changed adds no change record.
- **RULE-6:** Adding a comment doesn't add a change record.

## Screens

### Requirements list

- Shows every requirement, one per row, with its reference, title, priority, status and the name of its process (blank if none).
- The person can search for text that appears anywhere in the title or statement, ignoring upper and lower case.
- The person can show only the requirements with one chosen status.
- The person can start a new requirement from here.
- Choosing a requirement opens it in the requirement screen.

### Requirement screen

- Used both for a new requirement and for an existing one.
- Shows the reference (once there is one), and lets the person change the title, statement, rationale, priority, status and process. The process is chosen from the existing processes, or left blank.
- The person can save or cancel. Cancel leaves the requirement as it was.
- If a save is refused, the person's typing is kept, and each problem is shown beside the detail it concerns.
- For an existing requirement, the screen also shows:
  - the **discussion**: every comment, oldest first, with its author and when it was written, and a way to add a comment;
  - the **change history**: every change record, newest first.

### Actors and processes

- Actors have a list (name, and the number of processes that involve them) and a screen to add, change or remove one.
- Processes have a list (name, and the names of the actors involved) and a screen to add, change or remove one, where the actors involved are chosen from the existing actors.

## Needs that aren't about one feature

- **NEED-1:** Two people can work in the app at the same time. If they change different things, both of their changes are kept.
- **NEED-2:** If two people change the same thing at the same time, the second save never quietly overwrites the first. The second person is told someone else changed it first, is shown what it is now, and can make their change again.
- **NEED-3:** Everything is still there after the app is stopped and started again.
- **NEED-4:** Everything already in the app is still there after the app is upgraded to a new version.
