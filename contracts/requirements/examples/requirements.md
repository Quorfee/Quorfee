---
format: requirements/1
---
# Tool library

Neighbours lend each other tools. Volunteers keep track of the tools and who has borrowed them.

## People

### PERSON-volunteer: Volunteer

Someone who runs the library on a lending day.

- Can add, change and remove tools and categories.
- Can lend a tool and record its return.

### PERSON-neighbour: Neighbour

Someone who borrows tools.

- Can see which tools are in, and when a lent tool is due back.

## Things

### THING-category: Category

A group of tools, for example "Garden" or "Woodwork".

- **Can be:** added, changed, removed

| Id | Detail | Kind | Rules |
|---|---|---|---|
| category.name | Name | Text | Required. One line. At most 40 characters. No two the same, ignoring upper and lower case. |

### THING-tool: Tool

Something the library lends, for example "Hedge trimmer".

- **Can be:** added, changed, removed
- **Change history:** kept

| Id | Detail | Kind | Rules |
|---|---|---|---|
| tool.reference | Reference | Text | Given by the app, as RULE-tool-reference says. |
| tool.name | Name | Text | Required. One line. At most 60 characters. Existing data it refuses is kept, and must be fixed when it is next changed. No two the same, ignoring upper and lower case. |
| tool.notes | Notes | Text | Optional. Can run over several lines. At most 500 characters. |
| tool.condition | Condition | One of: Good, Worn, Needs repair | Required. Starts as Good. People can choose otherwise. Broken is no longer offered, and ones that have it keep it. Lost is deleted: during the upgrade, ones that have it become Needs repair. |
| tool.loan-days | Loan days | Whole number | Required. Between 1 and 28. Starts as 7. People can choose otherwise. |
| tool.weight | Weight in kilograms | Number | Existing data it refuses is fixed during the upgrade: a weight written in words becomes the number it says. Optional. Up to 1 decimal place. Between 0 and 100. |
| tool.categories | Categories | Links to Category | Optional. Removing a linked Category removes the link. |
| tool.added-at | Added | Date and time | Given by the app: when it was added. |

- **RULE-tool-reference:** A tool's reference is "T-" followed by a number, counting up from 1. It never changes and is never reused.

### THING-loan: Loan

One time a tool was lent.

- **Can be:** added, changed
- **Change history:** kept

| Id | Detail | Kind | Rules |
|---|---|---|---|
| loan.tool | Tool | Link to Tool | Required. A linked Tool can't be removed. |
| loan.borrower | Borrower | Text | Required. One line. At most 80 characters. |
| loan.lent-on | Lent on | Date | Given by the app: when it was added. |
| loan.lent-by | Lent by | Text | Given by the app: who added it. |
| loan.due-back | Due back | Date | Required. |
| loan.returned-on | Returned on | Date | Optional. |

- **RULE-one-loan-at-a-time:** A tool can't be lent while an earlier loan of it has no return date. The person is told who has it.
- **RULE-due-back:** A loan is due back no later than the tool's loan days after it was lent. Existing data it refuses is fixed during the upgrade: its due-back date becomes the latest the rule allows.

## Rules

- **RULE-refused-save:** When something is refused, nothing is saved, and the person is told in plain words which detail is wrong and why.

## Screens

### SCREEN-tools: Tools

- Shows every tool, one per row, with its reference, name, condition and whether it is lent out.
- The person can search for text in the name, ignoring upper and lower case.
- A volunteer can start a new tool from here.
- Choosing a tool opens it on the tool screen.

### SCREEN-tool: Tool

- Shows the tool's details, and lets a volunteer change them.
- Shows its loans, newest first, and its change history.
- A volunteer can lend it from here, or record its return.

## Needs that aren't about one feature

- **NEED-two-at-once** (two people at once): Two volunteers can work at the same time. The same thing is a whole Tool. The same thing is a whole Loan. The second save never quietly overwrites the first.
- **NEED-kept:** Everything already in the app is still there after the app is upgraded to a new version.
- **NEED-sign-in:** Signing in is OAuth 2.0 compliant.
- **NEED-accessible:** Every screen meets WCAG 2.2 level AA.
