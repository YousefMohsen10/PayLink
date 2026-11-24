# PayLink --- Prompt Log

> **Purpose:** Record AI prompts used during the PayLink project, why
> they were used, what they produced, and how the team reviewed the
> results.
>
> **Ownership:** The team member who uses an AI tool is responsible for
> recording the interaction and verifying any output before it is
> included in the project.

## 1. Prompt Log

Add one entry for each meaningful AI-assisted task. Keep entries in
chronological order and use the same ordering convention consistently.

### Entry \[ID\]

  -----------------------------------------------------------------------
  Field                               Details
  ----------------------------------- -----------------------------------
  Date                                YYYY-MM-DD

  Team member                         Name / role

  AI tool                             Tool and model/version, if known

  Task / area                         Requirements / Architecture /
                                      Backend / Frontend / Testing /
                                      DevOps / Documentation

  Related artifact                    File path, diagram name, PR, or
                                      issue

  Purpose                             What the team needed help with

  Prompt                              Paste the exact prompt used

  Output summary                      Briefly describe the useful output

  Verification                        How the output was checked

  Changes made                        What was edited, rejected, or
                                      adapted

  Final decision                      Accepted / Partially accepted /
                                      Rejected

  Reviewer                            Reviewer name, if applicable
  -----------------------------------------------------------------------

------------------------------------------------------------------------

## 2. Reusable Entry Template

Copy this section for every new prompt.

### Entry \[ID\]

-   **Date:**
-   **Team member:**
-   **AI tool / model:**
-   **Task / area:**
-   **Related artifact:**
-   **Purpose:**

**Exact prompt:**

``` text
Paste the prompt here.
```

**Output summary:**

-   

**Verification performed:**

-   

**Changes made after review:**

-   

**Final decision:** Accepted / Partially accepted / Rejected

**Reviewer:**

------------------------------------------------------------------------

## 3. Review Guidelines

Before using AI-generated content in PayLink:

1.  Compare it with the current project requirements and agreed scope.
2.  Check that technical suggestions fit the selected stack: .NET 10,
    ASP.NET Core, and Microsoft SQL Server.
3.  Review architecture and diagrams for consistency with the agreed
    Modular Monolith and Clean Architecture boundaries.
4.  Verify code by building and testing it; do not treat generated code
    as correct merely because it looks plausible.
5.  Check security-sensitive recommendations carefully, especially
    authentication, authorization, payment handling, idempotency, wallet
    ledger operations, and secrets management.
6.  Record important modifications and explain why generated suggestions
    were rejected or changed.
7.  Never include passwords, API keys, connection strings, access
    tokens, personal data, or other confidential information in prompts.

## 4. Transparency

-   AI assistance is a support tool, not a substitute for team
    understanding or review.
-   Team members remain responsible for submitted requirements,
    diagrams, code, tests, and documentation.
-   Record substantial AI assistance that influenced a deliverable.
    Trivial spelling or formatting assistance does not need a separate
    entry unless the course instructor requires it.
-   Follow the course instructor's rules for AI usage and disclosure. If
    the course provides a required format, that format takes precedence
    over this template.

## 5. Prompt Log Entries

*Add the team's actual entries below. No prompt entries have been
pre-filled.*
