---
format: profile/2
interview: "setup"
owner-type: "organisation"
owner: "Sam Example"
adapters:
  repository: "example/local-folder"
  storage: "example/plain-files"
answers:
  form-factors: ["web"]
  look-and-feel: "Calm and plain, with large type."
  change-method: ["example-light-review"]
planned:
  - question: "form-factors"
    option: "mobile"
    propose-at: "once a hundred people use it"
  - question: "form-factors"
    option: "desktop"
ask-later: ["data-location", "brand"]
gates:
  approve-security:
    - person: "Ana Example"
  review-security:
    - ai-role: "security-officer"
    - person: "Ana Example"
profile-changes:
  gate: "approve-suite-change"
  needs-approval: true
---
# Profile

The owner's suite-level choices: who the suite is for and who owns it, the adapter chosen for each capability, the other answers to the setup interview, and who holds each gate's responsibility. Change it only through a Change.
