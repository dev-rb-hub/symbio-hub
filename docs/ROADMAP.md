# Symbio Hub Roadmap

This roadmap describes direction, not commitments. Delivery status and live work items are tracked in the [Symbio Hub - Community Roadmap](https://github.com/users/dev-rb-hub/projects/1) and the [repository issues](https://github.com/dev-rb-hub/symbio-hub/issues).

Maintainers also keep a private north-star board for Pro and Enterprise planning, stage gates and claims-versus-evidence tracking: [Product & Platform Roadmap (private)](https://github.com/users/dev-rb-hub/projects/3). It is not publicly accessible; request access by opening a repository issue. Questions we are working through are in the [FAQ](faq.md), and longer-term ideas are in the [Regional Ecosystem Vision](regional-ecosystem-vision.md) and the [Global Vision](global-vision.md).

Maturity labels used across the docs:

- **Implemented** – working in this repository today.
- **Designed** – architecture agreed, not yet built.
- **Planned** – on the roadmap, not started.
- **Partner-dependent** – requires an accredited or regulated third party.

## MVP delivery status and known limitations

Epics 01 to 11 of the delivery stream were completed at **demo grade**: enough to show the end-to-end flow, not yet production-ready. Everything below runs against a **sandbox** payment provider and no real funds move.

Delivered at demo grade:

- Public guest and auth role routing flows.
- SME project posting, talent discovery and agreement handoff flows.
- Expert delivery workbench, escrow onboarding and live progress updates.
- Pinch payment runtime visibility, milestone lifecycle, settlement closeout and recurring billing.
- Completion evidence capture and settlement readiness checks.
- Admin compliance, operational controls and Pinch diagnostics from role settings.

Known limitations, all under review for this roadmap:

- Payments and escrow onboarding use sandbox or mock integrations; no real funds move.
- Business identity checks are format-level only, with no registry lookup or accredited KYC partner yet.
- Authentication and credential handling are demo-grade and must be hardened before any production use.
- Local environments are seeded with sample data at startup.
- Regional matching now supports a demo-grade postcode plus radius filter over a small built-in Australian location set, alongside the existing free-text location match. It is not yet backed by a licensed boundary dataset (for example ABS) and has no region-based polygon search.
- Data storage mixes a local relational store with Cosmos DB repositories and has not been consolidated or load-tested.
- Automated test coverage is limited to API and integration tests; there is no independent penetration test.

See the [compliance posture](compliance/README.md) for current security status.

## Horizon 1: Community platform (current)

Open-source marketplace connecting regional SMEs with vetted local technical talent.

- **Implemented:** role-based flows, project posting, talent discovery, agreements, expert workbench, completion evidence, milestone escrow using a sandbox-capable payment provider, admin operations.
- **Designed:** provider-neutral payment gateway port so the community payment provider is replaceable ([ADR 0001](architecture/adr/0001-provider-neutral-core-and-payment-gateway.md)).
- **Implemented:** repository security controls: Dependabot updates and alerts, secret scanning with push protection, CodeQL code scanning, private vulnerability reporting. Findings are tracked and triaged.
- **Planned:** review of the demo-grade areas listed under [known limitations](#mvp-delivery-status-and-known-limitations) above, then documentation baseline, hardened container image, image scanning, per-release SBOM and signed artefacts, regional pilot with local innovation hubs and universities, and supervised student and graduate cohorts using the Community edition as a learning platform (see the [Regional Ecosystem Vision](regional-ecosystem-vision.md)).
- **Implemented:** structured expert availability (hours per week with an "available until" expiry); talent discovery can filter by minimum hours per week, and expired or unset availability is treated as unknown rather than current.
- **Implemented (demo-grade):** structured regional matching for talent discovery: filter by postcode plus radius over a small built-in Australian location set, with free-text location search preserved. A licensed boundary dataset and region-polygon search remain planned.
- **Implemented (demo-grade):** downloadable PDF tax invoices for settled milestones, issued for the expert's share of the milestone payment with supplier and recipient ABNs and GST at 10% of the GST-inclusive amount. The platform processing fee is noted as a separate supply. Without a supplier ABN a plain invoice without GST is issued. No bank account details are stored or printed. ABN checks are format-level only, GST registration is assumed rather than verified, and the output is not reviewed by an accountant.
- **Planned (pilot candidates, hypotheses to test):**
  - Structured regional matching backed by a licensed boundary dataset (for example ABS), region-polygon search, and structured location on project scopes.
  - Lawyer-reviewed statement-of-work templates, including IP assignment and contractor terms (templates, not legal advice).
  - Credential evidence locker: experts attach insurance, licence or certification evidence with who verified it and when; the platform records status and references, not its own verification.
  - Accountant review of the tax invoice layout and GST-registration capture on supplier profiles.

## Horizon 2: Regulated-enterprise editions

Hosted editions for organisations with stricter security, identity and payments requirements. The community edition remains fully usable without these.

- **Designed:** identity assertion ingestion from accredited partners ([ADR 0003](architecture/adr/0003-identity-assertion-ingestion.md)); agent orchestration port with an open zero-trust control-plane boundary ([ADR 0002](architecture/adr/0002-agent-control-plane-boundary.md)); key vault or HSM-backed key management, asymmetric token signing, and OIDC sign-in with MFA and passkeys ([ADR 0004](architecture/adr/0004-cryptography-key-management-and-authentication.md)).
- **Planned:**
  - Enterprise payment gateway adapters behind the payment port.
  - Append-only audit trail and signed completion evidence.
  - AI-assisted scoping and artefact vetting with human sign-off, an agentic software factory with templates, and agent security and compliance guardrails (see the [FAQ](faq.md)).
  - Scalable containerised microservice and event-streaming options, adapters for managed agent and AI runtimes (for example AWS Bedrock, Claude Managed Agents, Azure AI Foundry, NVIDIA sandbox runtimes), and self-hosted, managed-cloud and sovereign deployment options.
  - AI learning modules and certification pathways for the Community edition and targeted enterprise programs.
  - Sovereign Australian hosting, policy-as-code and tenant isolation.
  - Supplier-assessment documentation (see [compliance](compliance/README.md)).
  - Signal-only payment adapter: emits "evidence verified, ready for release" to a buyer's own payment or invoicing system without the platform holding funds.
  - Skill mapping that translates corporate job titles into small-business micro-skills, with AI assistance and human review.
  - Pro: aggregate regional statistics widgets for hubs, councils and sponsors, published only from real pilot data.
- **Partner-dependent:** KYC/AML screening, digital identity assertions, bank or treasury integrations, and a verified business-account badge issued as an identity assertion by a financial institution (no financial data shared).

## Horizon 3: Sovereign and public-sector deployments

- **Planned:** deployment onto protected or government-hosted environments, federated identity, regional impact reporting, and optional allocation tracking for sponsored compute.
- **Partner-dependent:** sponsor-funded grant allocation tracking, where a sponsor pays through a regulated partner and the platform only records allocations. The platform does not hold stored-value credits.

## Horizon 4: Global replication (exploratory)

Australia remains the first and primary region. This horizon explores letting other regions and enterprises host, own and support the same open core under their own laws, as independent sovereign cells rather than one global marketplace. Detail, legal considerations and stage gates are in the [Global Vision](global-vision.md).

- **Designed:** jurisdiction cells and region packs, so a new jurisdiction is added through adapters, policy and templates, not code forks ([ADR 0005](architecture/adr/0005-jurisdiction-cells-and-region-packs.md), Proposed).
- **Planned:**
  - Customer-owned (own-hosted) deployment kit: signed images, per-cloud infrastructure-as-code and a hardened runtime.
  - Trademark and naming policy and contributor sign-off (DCO or CLA) before third parties host or resell.
  - Optional, opt-in federation between regional cells using minimal metadata.
  - Distribution through cloud marketplaces and public-sector procurement panels, pursued only after the evidence they require exists.
- **Partner-dependent:** a licensed payments partner, an accredited identity partner and local counsel in every jurisdiction; regional host operators.

## Initiative index

High-level themes behind the horizons above. Maintainers track them as initiatives INI-00 to INI-15 on the private planning board linked at the top of this page; the IDs let prospective design partners refer to a theme when requesting access. Nothing here is a commitment, and no dates are implied.

| ID | Theme | Horizon | Status | Reference |
| :--- | :--- | :--- | :--- | :--- |
| INI-00 | Readiness matrix and documentation baseline | 1 | **Planned** | [Compliance posture](compliance/README.md) |
| INI-01 | Provider-neutral payment gateway port | 1 to 2 | **Designed** | [ADR 0001](architecture/adr/0001-provider-neutral-core-and-payment-gateway.md) |
| INI-02 | Bank or treasury-held escrow adapter | 2 | **Partner-dependent** | [Architecture overview](architecture/overview.md) |
| INI-03 | Agent orchestration port and control-plane adapter | 2 | **Designed** | [ADR 0002](architecture/adr/0002-agent-control-plane-boundary.md) |
| INI-04 | Identity assertion ingestion (screening done by accredited partners) | 2 | **Designed** / **Partner-dependent** | [ADR 0003](architecture/adr/0003-identity-assertion-ingestion.md) |
| INI-05 | Compliance control mapping and supplier-assessment pack | 2 | **Planned** | [Compliance posture](compliance/README.md) |
| INI-06 | Sovereign hosting and hardened runtime | 2 to 3 | **Planned** | [Horizon 2](#horizon-2-regulated-enterprise-editions) |
| INI-07 | Audit trail and signed evidence | 2 | **Planned** | [Architecture overview](architecture/overview.md) |
| INI-08 | Secure delivery pipeline: SBOM, image scanning, signed artefacts | 1 to 2 | **Planned** | [Horizon 1](#horizon-1-community-platform-current) |
| INI-09 | AI-assisted project scoping with human sign-off | 2 | **Planned** | [FAQ](faq.md) |
| INI-10 | Pro artefact vetting with explainable verdicts | 2 | **Planned** | [FAQ](faq.md) |
| INI-11 | Sponsored allocation tracking and regional impact reporting | 3 | **Planned** | [Horizon 3](#horizon-3-sovereign-and-public-sector-deployments) |
| INI-12 | Community pilot enablement | 1 | **Planned** | [Regional Ecosystem Vision](regional-ecosystem-vision.md) |
| INI-13 | Jurisdiction cells and region packs | 3 to 4 | **Designed** | [ADR 0005](architecture/adr/0005-jurisdiction-cells-and-region-packs.md) |
| INI-14 | Own-hosted deployment kit and marketplace distribution readiness | 2 to 4 | **Planned** | [Global Vision](global-vision.md) |
| INI-15 | Legal and IP readiness: trademark policy, contributor sign-off, jurisdiction legal checklist | 1 to 4 | **Planned** | [Global Vision](global-vision.md#legal-considerations-by-jurisdiction) |

## Product guardrails for new ideas

- No sharing of an SME's project postings or activity with a financial institution or other third party without that SME's explicit, opt-in request (for example "introduce me to a finance partner").
- No claims of bank, government or enterprise partnership without a written, linked source.
- No storage of bank account details or card data where a tokenised alternative exists.
- No claim that Symbio Hub is available, certified or listed in any marketplace, panel or jurisdiction outside Australia without a written, linked source.
- Ideas are hypotheses to validate in a pilot; they are not commitments.

## Cross-cutting principles

See the [architecture overview](architecture/overview.md): a provider-neutral core, ports and adapters, strict separation from the agent control plane, and evidence-backed claims.
