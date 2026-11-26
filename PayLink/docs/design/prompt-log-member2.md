# PayLink --- AI Prompt Log

**Project:** PayLink --- Bill Payment Platform\
**Architecture:** Modular Monolith with Clean Architecture\
**Backend:** .NET 10 / ASP.NET Core\
**Database:** Microsoft SQL Server\
**Diagram language:** PlantUML

> This log records substantial AI-assisted design work. The Use Case and
> Domain Class Diagram entries are marked Accepted based on the earlier
> project work. The Domain Class prompt below is reproduced from the
> exact wording available in the conversation. The earlier Use Case
> prompt's verbatim text was not available in the retrievable context,
> so its prompt is reconstructed from the recorded scope and is
> explicitly identified as such. The remaining diagram outputs were
> generated earlier, but their final acceptance decisions were not
> recorded; their statuses are provisional and must be confirmed by the
> team.

## 1. Status definitions

  -----------------------------------------------------------------------
  Status                              Meaning
  ----------------------------------- -----------------------------------
  **Accepted**                        Reviewed and accepted for the
                                      project; no material changes
                                      required.

  **Partially Accepted**              Useful output was retained, but
                                      some parts were changed, removed,
                                      or need correction.

  **Rejected**                        Output was not used because it was
                                      incorrect, inconsistent with
                                      requirements, or unsuitable.
  -----------------------------------------------------------------------

Do not mark an output Accepted just because it was generated. Review it
against the requirements first.

------------------------------------------------------------------------

# 2. Prompt entries

## PL-PROMPT-001 --- Use Case Diagram

  -----------------------------------------------------------------------
  Field                               Details
  ----------------------------------- -----------------------------------
  Date                                2026-11-24

  Team member                         Member 2 --- Architecture Lead

  AI tool                             ChatGPT

  Area                                Design / UML

  Artifact                            `docs/design/use-case/`

  Status                              **Accepted**

  Purpose                             Create the system-level Use Case
                                      Diagram for PayLink.

  Record note                         Earlier work was recorded as
                                      accepted. The exact original prompt
                                      wording was not available in the
                                      retrievable conversation context;
                                      the prompt below is reconstructed
                                      from the recorded scope and output,
                                      not a verbatim transcript.
  -----------------------------------------------------------------------

### Prompt

``` text
Act as a Senior Software Architect and UML specialist with experience in FinTech systems, bill payment platforms, and software requirements engineering.

I am designing PayLink, a bill payment platform. The project is implemented as a Modular Monolith using Clean Architecture, with a .NET 10 / ASP.NET Core backend, a React frontend, and Microsoft SQL Server as the relational database.

Create a comprehensive UML Use Case Diagram using PlantUML.

The diagram should describe the system from the perspective of its external actors and the capabilities PayLink provides. Keep it at the system/use-case level; do not include implementation classes, database tables, controllers, or internal code details.

### Actors
Include the relevant actors and external systems:
- Customer
- Agent
- Administrator
- Support staff
- External Biller
- Notification Provider

Show actor generalization only where justified by shared responsibilities. Do not introduce unnecessary actors.

### Main functional areas and use cases

1. Account and access management:
   - Register
   - Log in / Log out
   - Manage profile
   - Manage account-related settings

2. Wallet:
   - View wallet balance
   - View wallet transaction history
   - Add funds, only if supported by the approved requirements
   - Hold/reserve funds for a payment
   - Release held funds or settle a transaction

3. Billers and services:
   - Browse billers
   - Browse biller services
   - Select a service
   - Inquire about a bill

4. Bill payment:
   - Initiate payment
   - Calculate applicable fees
   - Review payment details
   - Confirm payment
   - Submit payment to the external biller
   - Check payment status
   - View payment history

5. Refunds and support:
   - Request a refund
   - Review a refund request
   - Handle customer support inquiries

6. Administration and operations:
   - Manage users and roles
   - Manage billers and services
   - Configure fees and promotions
   - Review transactions
   - Monitor payment operations
   - Perform reconciliation and review discrepancies
   - Review audit information

7. Notifications:
   - Send payment notifications
   - Send status updates
   - Notify users about relevant account or refund events

### UML relationship requirements
- Use <<include>> for mandatory reusable behavior.
- Use <<extend>> only for optional or conditional behavior.
- Use actor associations to show who initiates or participates in each use case.
- Show external biller and notification provider interactions clearly.
- Avoid misleading relationships and unnecessary crossing lines.
- Keep the system boundary clearly labeled PayLink.
- Use packages or visual groupings when they improve readability, without changing UML semantics.

### Output requirements
1. Return valid PlantUML source code.
2. Use a readable left-to-right layout where practical.
3. Give use cases concise verb-based names.
4. Do not invent business capabilities that are not stated or clearly implied by the scope.
5. Add notes only when they clarify an important business rule.
6. Ensure the result is suitable for an Advanced Software Engineering university project.
7. Return the complete PlantUML code only.
```

### Output summary

System-level view of PayLink actors and their interactions with account,
wallet, biller catalog, payment, refund/support, administration,
reconciliation, and notification capabilities.

### Verification / changes to record

-   Verify every use case against the approved requirements.
-   Confirm optional features (for example, adding funds) are actually
    in scope.
-   Check `include` and `extend` directions and semantics.
-   Confirm actor responsibilities with the Requirements Lead.
-   Record removed or renamed use cases: `TODO`.

------------------------------------------------------------------------

## PL-PROMPT-002 --- Domain Class Diagram

  -----------------------------------------------------------------------------------
  Field                               Details
  ----------------------------------- -----------------------------------------------
  Date                                2026-11-24

  Team member                         Member 2 --- Architecture Lead

  AI tool                             ChatGPT

  Area                                Design / UML / Domain Model

  Artifact                            `docs/design/class/paylink-domain-class.puml`

  Status                              **Accepted**

  Purpose                             Produce the core PayLink domain class model and
                                      its business relationships.

  Record note                         Prompt reproduced from the wording available in
                                      the conversation.
  -----------------------------------------------------------------------------------

### Prompt

``` text
Act as a Senior Software Architect specializing in FinTech systems, Domain-Driven Design (DDD), and Clean Architecture.

I am designing the Class Diagram for PayLink, a bill payment platform built using .NET 10, ASP.NET Core, and Microsoft SQL Server.

The architecture follows a Modular Monolith approach with Clean Architecture.

Create a comprehensive UML Domain Class Diagram using PlantUML.

### Business Domain Requirements

The diagram must cover:

1. Accounts & Wallet
   - Account
   - Wallet
   - LedgerEntry
   - Account roles and verification tiers.

2. Payment Processing
   - Payment
   - PaymentStateHistory
   - IdempotencyRecord
   - Payment lifecycle and relationships.

3. Biller Catalog & Integration
   - Biller
   - BillerService
   - IBillerAdapter
   - BillerAdapterFactory

4. Fees & Commissions
   - IFeeStrategy
   - FixedFeeStrategy
   - PercentageFeeStrategy
   - TieredFeeStrategy
   - PromotionOverride

5. Fraud Checks
   - IFraudRule
   - Fraud evaluation responsibilities.

6. Refunds & Auditing
   - RefundRequest
   - AuditLog

7. Notifications
   - Notification

8. Reconciliation
   - ReconciliationReport
   - ReconciliationDiscrepancy

### Important Architectural Constraints

- Represent associations, aggregations, compositions, and dependencies correctly.
- Include multiplicities wherever applicable.
- Use interfaces for strategies and external integrations.
- Model wallet transactions using an immutable ledger.
- Wallet balances must be derived from ledger entries, not stored as independently maintained balance fields.
- Payment must support idempotency.
- Represent the payment state history separately from the Payment entity.
- Completed payments must not be directly changed into refunded payments; refunds must be represented through a separate RefundRequest and compensating ledger entries.
- Keep the diagram focused on domain concepts rather than controllers, DTOs, repositories, or framework-specific infrastructure classes.

### Payment States

The payment lifecycle has exactly eight states:

- Initiated
- FundsHeld
- Rejected
- SentToBiller
- Completed
- Failed
- Unknown
- Refunded

Completed, Rejected, and Refunded are terminal states.

### Output Requirements

1. Generate valid PlantUML source code.
2. Organize classes into logical packages representing business domains.
3. Include attributes and important domain operations.
4. Use correct UML relationships and multiplicities.
5. Add explanatory notes for important business rules.
6. Avoid unnecessary complexity and duplicated entities.
7. Ensure the result is readable and suitable for an Advanced Software Engineering university project.

Return the complete PlantUML code only.
```

### Output summary

Domain-level model covering Accounts/Wallet, Ledger, Payment Processing,
Biller Catalog, Fee Strategies, Fraud Rules, Refunds, Audit,
Notifications, and Reconciliation.

### Verification / changes to record

-   Verify class ownership and module boundaries against the agreed
    modular structure.
-   Confirm the ledger is the source of truth for wallet movements.
-   Validate payment state transitions and terminal states.
-   Confirm multiplicities and lifecycle ownership.
-   Keep controllers, DTOs, repositories, and EF Core infrastructure
    outside this domain diagram.
-   Record changes made after review: `TODO`.

------------------------------------------------------------------------

## PL-PROMPT-003 --- Pay a Bill Sequence Diagram

  -----------------------------------------------------------------------
  Field                               Details
  ----------------------------------- -----------------------------------
  Date                                2026-11-24

  Team member                         Member 2 --- Architecture Lead

  AI tool                             ChatGPT

  Area                                Design / UML / Payment Workflow

  Artifact                            `docs/design/sequence/`

  Status                              **Partially Accepted ---
                                      provisional, confirm after review**

  Purpose                             Describe the end-to-end
                                      interactions required to pay a
                                      bill.

  Record note                         A PlantUML sequence diagram was
                                      generated earlier. Final approval
                                      and exact changes were not
                                      recorded; status is provisional.
  -----------------------------------------------------------------------

### Prompt

``` text
Act as a Senior Software Architect experienced in FinTech payment processing, distributed systems, and UML sequence diagrams.

Design a UML Sequence Diagram in PlantUML for the "Pay a Bill" use case in PayLink.

PayLink is a bill payment platform built with a .NET 10 / ASP.NET Core backend, React frontend, and Microsoft SQL Server. Its architecture is a Modular Monolith following Clean Architecture. External billers are integrated through adapter interfaces so that each biller can have a different API contract and communication behavior.

### Participants
Include relevant participants such as:
- Customer
- React Client
- API / Payment endpoint
- Payment Application Service
- Biller Catalog / Biller Adapter Factory
- Selected Biller Adapter
- External Biller
- Fee Calculator / Fee Strategy
- Fraud Check / Rules
- Wallet service
- Ledger
- Idempotency store
- Payment persistence
- Notification service

Keep participants at an appropriate architectural level. Do not expose every internal class or database table unless it clarifies an important interaction.

### Main successful flow
1. Customer selects a biller and service.
2. Customer submits bill inquiry details.
3. PayLink validates the request and obtains bill details through the selected external biller adapter.
4. PayLink calculates the applicable service fee and total amount.
5. Customer reviews and confirms the payment.
6. The API validates the authenticated customer and request.
7. The system checks the idempotency key to prevent duplicate processing.
8. The system creates or initializes the payment record.
9. Fraud rules evaluate the payment context.
10. The wallet places the required amount on hold using ledger entries.
11. The payment is submitted to the external biller through the adapter.
12. The system processes the biller response.
13. On confirmed success, held funds are settled through ledger entries and the payment is marked Completed.
14. The system records the state transition and sends a notification.
15. The customer receives the final payment result.

### Alternative and failure flows
Use UML alt/opt/loop fragments where appropriate:
- Invalid request or unauthorized access.
- Invalid or expired bill inquiry.
- Duplicate request with the same idempotency key.
- Reuse of an idempotency key with a different request payload.
- Fraud rule rejection.
- Insufficient wallet funds.
- Biller rejection.
- Biller timeout or unavailable service.
- Unknown biller result where the system cannot safely determine whether the biller processed the payment.
- Retry or status inquiry without creating a duplicate payment.
- Notification failure without reversing a successfully completed payment.

### Important business rules
- Do not send a payment to the biller before required validations and wallet hold have succeeded.
- A duplicate request must not create a second payment or debit.
- A timeout does not automatically mean the biller rejected the payment.
- If the biller outcome is unknown, represent the payment as Unknown and show a safe reconciliation/status-check path.
- Do not release held funds until the system has a reliable outcome that permits release.
- Use immutable ledger entries for wallet holds, settlement, and release.
- Keep payment state history separate from the current payment state.
- Notifications are not the source of truth for payment status.

### Output requirements
1. Return valid PlantUML sequence diagram code.
2. Use meaningful participant names and clear message labels.
3. Use alt, opt, and loop fragments appropriately.
4. Make synchronous and asynchronous interactions distinguishable.
5. Avoid inventing undocumented provider behavior.
6. Keep the diagram detailed enough for design review but readable.
7. Return the complete PlantUML code only.
```

### Output summary

Bill inquiry, fee calculation, fraud checks, idempotency, wallet holds,
biller submission, uncertain outcomes, settlement/release, and
notifications.

### Verification / changes to record

-   Confirm the actual biller protocol and whether it is synchronous,
    asynchronous, or mixed.
-   Review timeout, retry, and Unknown-state handling.
-   Confirm the order of wallet hold and biller submission.
-   Record exact corrections required before approval: `TODO`.

------------------------------------------------------------------------

## PL-PROMPT-004 --- Refund a Failed Payment Sequence Diagram

  -----------------------------------------------------------------------
  Field                               Details
  ----------------------------------- -----------------------------------
  Date                                2026-11-24

  Team member                         Member 2 --- Architecture Lead

  AI tool                             ChatGPT

  Area                                Design / UML / Refund Workflow

  Artifact                            `docs/design/sequence/`

  Status                              **Partially Accepted ---
                                      provisional, confirm after review**

  Purpose                             Describe refund handling or release
                                      of funds after a failed or
                                      refundable payment.

  Record note                         A PlantUML sequence diagram was
                                      generated earlier. Final approval
                                      and exact changes were not
                                      recorded; status is provisional.
  -----------------------------------------------------------------------

### Prompt

``` text
Act as a Senior FinTech Software Architect and UML specialist.

Create a PlantUML Sequence Diagram for the "Refund a Payment" workflow in PayLink.

PayLink is a bill payment platform built with .NET 10 / ASP.NET Core, React, and Microsoft SQL Server. It follows Modular Monolith architecture with Clean Architecture. Wallet accounting is based on immutable ledger entries.

### Participants
Include relevant participants:
- Customer
- React Client
- API
- Refund Application Service
- Payment module
- Wallet module
- Ledger
- Refund persistence
- External Biller or Biller Adapter, if biller-side confirmation is required
- Notification service

### Main workflow
1. Customer views a payment and requests a refund, where the payment is eligible.
2. API authenticates the customer and authorizes access to the payment.
3. System loads the payment and checks its current state and refund eligibility.
4. System checks for an existing refund request to prevent duplicate processing.
5. System creates a RefundRequest with an appropriate initial status.
6. If external biller confirmation is required, the system communicates through the selected biller adapter.
7. System determines whether the refund can be approved.
8. Wallet accounting is updated using compensating ledger entries; do not mutate or delete historical ledger entries.
9. Refund status and payment history are updated consistently.
10. Customer is notified of the result.

### Alternative flows
Represent:
- Payment is not eligible for refund.
- Customer does not own the payment and is not authorized.
- Duplicate refund request.
- Refund already processed.
- External biller rejects or cannot confirm the refund.
- External biller timeout or unknown result.
- Internal processing failure.
- Notification delivery failure.

### Business constraints
- A completed payment must not be overwritten to erase its original outcome.
- Refunds must be represented as separate business records and compensating ledger movements.
- Do not delete or edit the original payment ledger entries.
- Repeated requests cannot create duplicate refunds.
- Keep refund status distinct from the original payment status where appropriate.
- Do not claim a refund succeeded until required business and accounting operations have succeeded.
- Do not assume every biller supports the same refund protocol.

### Output requirements
- Return valid PlantUML sequence diagram code only.
- Use alt/opt/loop fragments for alternative paths.
- Clearly distinguish internal processing from external biller communication.
- Include meaningful message names and response paths.
- Avoid inventing unsupported refund policies.
- Keep the result readable and suitable for an architecture review.
```

### Output summary

Refund request lifecycle, eligibility validation, duplicate protection,
optional biller confirmation, compensating ledger entries, status
updates, and notifications.

### Verification / changes to record

-   Confirm refund eligibility rules and who can approve refunds.
-   Confirm whether refunds are customer-initiated, support-initiated,
    automatic, or a combination.
-   Confirm biller-specific refund capabilities.
-   Validate accounting treatment and idempotency.
-   Record final review outcome and changes: `TODO`.

------------------------------------------------------------------------

## PL-PROMPT-005 --- Payment State Machine Diagram

  -----------------------------------------------------------------------
  Field                               Details
  ----------------------------------- -----------------------------------
  Date                                2026-11-24

  Team member                         Member 2 --- Architecture Lead

  AI tool                             ChatGPT

  Area                                Design / UML / Payment Lifecycle

  Artifact                            `docs/design/state/`

  Status                              **Partially Accepted ---
                                      provisional, confirm after review**

  Purpose                             Model the valid lifecycle and
                                      transitions of a PayLink payment.

  Record note                         A PlantUML state diagram was
                                      generated earlier. Final approval
                                      and exact changes were not
                                      recorded; status is provisional.
  -----------------------------------------------------------------------

### Prompt

``` text
Act as a Senior Software Architect specializing in payment systems, domain modeling, and UML state machines.

Create a UML State Machine Diagram in PlantUML for the Payment entity in PayLink.

PayLink is a bill payment platform implemented using .NET 10 / ASP.NET Core and Microsoft SQL Server. It follows Modular Monolith architecture with Clean Architecture.

### Required payment states
The payment lifecycle has exactly these eight states:
1. Initiated
2. FundsHeld
3. Rejected
4. SentToBiller
5. Completed
6. Failed
7. Unknown
8. Refunded

Do not add extra payment states. If a refund-request lifecycle needs to be shown, represent it separately or explain it in a note rather than silently adding states to Payment.

### State transition requirements
Model the payment lifecycle from initiation through validation, wallet reservation, biller submission, and final outcome.

Consider:
- Payment initiated.
- Validation succeeds or fails.
- Wallet hold succeeds or fails.
- Payment is submitted to the biller.
- Biller confirms success.
- Biller rejects the request.
- Biller times out or returns an ambiguous result.
- A status inquiry or reconciliation process later resolves an Unknown outcome.
- A payment becomes eligible for a refund and a refund is completed.

### Important constraints
- Completed, Rejected, and Refunded are terminal states.
- Unknown is not equivalent to Failed.
- A timeout must not automatically be interpreted as a biller rejection.
- A payment in Unknown may transition only through a reliable status-resolution process.
- A payment must not be marked Completed before the biller outcome and required internal accounting are confirmed.
- Refund processing must preserve the original payment history and use compensating ledger entries.
- Show guards or transition labels where they clarify conditions.
- Do not invent transitions that violate the business lifecycle.

### Output requirements
1. Return valid PlantUML state diagram code only.
2. Label transitions with meaningful events and, where useful, guards/actions.
3. Clearly identify initial and terminal states.
4. Add concise notes for non-obvious rules.
5. Ensure consistency with the PayLink Domain Class Diagram and Pay a Bill Sequence Diagram.
```

### Output summary

Finite-state model for the eight specified payment states, including
successful, rejected, failed, unknown, and refunded outcomes.

### Verification / changes to record

-   Check every transition against the payment sequence diagrams.
-   Confirm terminal states and which states can be resolved later.
-   Ensure Unknown is not treated as Failed.
-   Verify that exactly eight payment states are present.
-   Record final review outcome and changes: `TODO`.

------------------------------------------------------------------------

## PL-PROMPT-006 --- Entity Relationship Diagram (ERD)

  -----------------------------------------------------------------------
  Field                               Details
  ----------------------------------- -----------------------------------
  Date                                2026-11-24

  Team member                         Member 2 --- Architecture Lead

  AI tool                             ChatGPT

  Area                                Design / Data Modeling

  Artifact                            `docs/design/er/`

  Status                              **Partially Accepted ---
                                      provisional, confirm after review**

  Purpose                             Create a relational data model
                                      consistent with PayLink's domain
                                      and SQL Server.

  Record note                         An ER Diagram prompt and PlantUML
                                      output were part of the earlier
                                      design work. Final approval and
                                      exact changes were not recorded;
                                      this status is provisional.
  -----------------------------------------------------------------------

### Prompt

``` text
Act as a Senior Database Architect and FinTech Data Modeler with strong experience in Microsoft SQL Server, relational database design, and payment systems.

Design an Entity Relationship Diagram (ERD) for PayLink, a bill payment platform built using .NET 10 / ASP.NET Core, React, and Microsoft SQL Server.

The architecture is a Modular Monolith following Clean Architecture. The domain includes accounts, wallets, ledger entries, billers, biller services, payments, refunds, fees, fraud checks, notifications, audit records, and reconciliation.

Create the ERD using valid PlantUML entity-relationship notation.

### Data areas to cover
1. Accounts and identity-related profile data.
2. Wallets and immutable ledger entries.
3. Billers and their services.
4. Payments and payment state history.
5. Idempotency records.
6. Refund requests and their relationship to original payments.
7. Fee configuration and fee calculation records where persistence is required.
8. Fraud review or decision records where persistence is required.
9. Notifications and delivery status.
10. Audit logs.
11. Reconciliation reports and discrepancies.

### Relational modeling requirements
- Show primary keys and foreign keys.
- Show cardinalities and optionality.
- Identify unique business keys where appropriate.
- Avoid storing derived wallet balances as an independent source of truth.
- Preserve immutable ledger history.
- Make idempotency records unique within the appropriate account or operation scope.
- Preserve payment state history rather than storing only the latest state.
- Model refunds as separate records associated with the original payment.
- Use appropriate decimal precision for monetary values.
- Include created/updated timestamps where justified.
- Avoid unnecessary duplication and tables for concepts that do not need persistence.
- Keep the schema compatible with Microsoft SQL Server.
- Do not use PostgreSQL-specific data types, syntax, or features.

### Architecture and consistency requirements
- Keep the ERD focused on persisted relational data, not application services or domain interfaces.
- Ensure entities correspond sensibly to the Domain Class Diagram.
- Ensure relationships support the payment and refund workflows.
- Do not assume all external billers expose identical data or behavior.
- Do not invent unconfirmed business requirements. Clearly mark assumptions requiring confirmation.

### Output requirements
1. Return valid PlantUML ERD source code.
2. Use clear entity names and readable attribute names.
3. Mark primary and foreign keys clearly.
4. Show relationship cardinalities.
5. Add notes for important constraints that cannot be expressed clearly in the diagram.
6. Keep the diagram readable and appropriate for an Advanced Software Engineering project.
7. Return the complete PlantUML code only.
```

### Output summary

Relational model for PayLink's persisted data, aligned with the domain
model and SQL Server as the selected database.

### Verification / changes to record

-   Validate tables and relationships against approved requirements.
-   Confirm SQL Server data types, decimal precision, indexes, and
    uniqueness constraints during implementation.
-   Review whether identity data belongs in the application schema or
    ASP.NET Core Identity tables.
-   Ensure wallet balances are derived from ledger movements or a
    clearly governed projection.
-   Record final review outcome and changes: `TODO`.

------------------------------------------------------------------------

# 3. Final team review record

Complete this table after the Architecture Lead and Integration &
Quality Lead review the diagrams.

  --------------------------------------------------------------------------
  Diagram        Initial status Final team     Reviewer       Notes / PR
                 in this log    decision                      
  -------------- -------------- -------------- -------------- --------------
  Use Case       Accepted       TODO           TODO           TODO

  Domain Class   Accepted       TODO           TODO           TODO

  Pay a Bill     Partially      TODO           TODO           TODO
  Sequence       Accepted ---                                 
                 provisional                                  

  Refund         Partially      TODO           TODO           TODO
  Sequence       Accepted ---                                 
                 provisional                                  

  Payment State  Partially      TODO           TODO           TODO
  Machine        Accepted ---                                 
                 provisional                                  

  ER Diagram     Partially      TODO           TODO           TODO
                 Accepted ---                                 
                 provisional                                  
  --------------------------------------------------------------------------

## 4. General AI usage and verification rules

1.  AI-generated diagrams are proposals and must be reviewed against the
    team's requirements.
2.  The Requirements Lead confirms business scope and terminology.
3.  The Architecture Lead confirms domain boundaries, UML correctness,
    and consistency between diagrams.
4.  The Integration & Quality Lead checks cross-document consistency and
    records review findings.
5.  The team must understand every accepted diagram and be able to
    explain its important decisions.
6.  Never include passwords, API keys, connection strings, access
    tokens, personal data, or other confidential information in prompts.
7.  Any material prompt revision or regeneration that changes a
    deliverable should be recorded as a new entry or as a clearly
    documented revision.
