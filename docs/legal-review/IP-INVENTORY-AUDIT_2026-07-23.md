# IP Inventory Audit — PrimeForge

**DRAFT — INTERNAL IP TRIAGE, NOT LEGAL ADVICE, ALL CLASSIFICATIONS REQUIRE ATTORNEY/PROFESSIONAL
VERIFICATION BEFORE ANY FILING OR DISCLOSURE DECISION.**

**Prepared:** 2026-07-23 · **Prepared by:** Claude (Sonnet 5), independent internal audit pass
**Directive:** Owner-ordered full internal IP audit, all BeltUp LLC products, pre-counsel review.
Re-derive from first principles; do not trust prior "patentable"/"IP"/"proprietary" labels as given —
many earlier BeltUp docs were produced by Gemini, which the owner has directly observed to fabricate
claims, push toward non-patentable filings, and sometimes casually expose real trade secrets.
**Scope:** PrimeForge repo only (`N:\Source\BeltUpLLC\PrimeForge`), plus its own linked document set at
`G:\My Drive\PrimeForge\PF-DOC-*` (the project's own canonical doc home per project memory) and the
project's PM memory file. No other BeltUp repo was read or touched (lane discipline).

---

## 0. Methodology & source labeling

Every claim below is labeled per the `legal-research` skill's verification convention:

- **VERIFIED PRIMARY** — the actual document/source file was read directly by this audit.
- **VERIFIED SECONDARY** — reported by a source but not independently confirmed against a primary
  document.
- **NOT VERIFIED** — could not confirm.

Nearly everything in this audit is **VERIFIED PRIMARY** against the actual repo files, the actual
`PF-DOC-*` documents on Drive, and the actual source code — all were opened and read directly, not
inferred. Legal doctrine citations (35 U.S.C. §101/102/103, Alice Corp.) are **VERIFIED SECONDARY**:
cited from the audit-task prompt and general legal knowledge, not independently re-fetched from
primary case text in this pass — flagged honestly rather than presented as freshly verified caselaw
research.

**Documents read (primary sources for this audit):**
`G:\My Drive\PrimeForge\PF-DOC-001` through `PF-DOC-015`, `PF-PLAN-001`; PrimeForge repo `README.md`,
`RELEASE-REVIEW.md`, `NOTICE`, `LICENSE`; `PrimeNumberGenerator2010/README.md`,
`RECONSTRUCTION.md`, `CONTRIBUTORS.md`; `public-release/README.md`; the worktree branch
`claude/resource-management-delegation-346432` (`docs/PF-DOC-013...md`,
`docs/PF-BUILD-2026-07-12-millerrabin.md`, `PrimeForge.Core/MillerRabinEngine.cs`); a full-repo
grep of `.cs`/`.cpp`/`.h`/`.cu` source for `trade secret|proprietary|confidential` headers (master
branch — zero hits); the PM project memory file for PrimeForge.

**Important framing finding, upfront:** unlike the pattern the owner described (Gemini-authored docs
asserting unverified "patentable"/"proprietary" labels that nobody checked), **PrimeForge's own
document set has already substantially done this self-correction once**, in real time, on
2026-07-12–13. `PF-DOC-013` (a Claude-authored reclassification review), `PF-DOC-014` (an owner
ruling), and `PF-DOC-007 v1.1.0` (the reconciled register) already walked through most of the
disclosure-vs-protection tension this audit was asked to hunt for, and reached materially sound
conclusions. This audit's job is to (a) independently confirm that self-correction actually holds up,
(b) find anything it missed, and (c) flag anything upstream of it that still reads as an
unverified Gemini-style overclaim. Findings below reflect that — most items are "prior self-audit
was correct," a smaller number are genuinely new findings this pass adds.

---

## 1. The disclosure incident — factual timeline (VERIFIED PRIMARY, from PF-DOC-007/013/014/015 and repo git log)

1. **2026-06-27 to 2026-06-28:** Internal `PF-DOC-001` through `PF-DOC-007`, `PF-PLAN-001` drafted.
   `PF-DOC-007` v1.0 lists five trade secrets (TS-001..005) and patent candidate PC-001 as
   "never open-sourced," all `RESTRICTED`/`TRADE SECRET`.
2. **2026-07-12:** PrimeForge released publicly on GitHub (`github.com/BeltUp-LLC/PrimeForge`,
   commit `233f47b`), under the **MIT** license — **without anyone re-reading `PF-DOC-007` first**.
   This disclosed the full segmented sieve, thermal governor, LEB128 gap-encoding writer, SQLite
   coordinator, and sequence-reordering consumer (TS-001–005) and the PC-001 combination claim.
   `PF-DOC-007` Section 6 records this candidly as a process failure, not a cover-up.
3. **Same day, second pass:** a release-review agent found six source files still carrying literal
   `PROPRIETARY AND CONFIDENTIAL` / `TRADE SECRET` headers staged for the same commit
   (`SegmentedSieveEngine.cs`, `ThermalGovernor.cs`, `NativeSieve.cs`, and three native C++/CUDA
   files) and refused to strip them without an explicit owner call (`RELEASE-REVIEW.md`, VERIFIED
   PRIMARY) — correctly treating a file-level trade-secret marking as something an agent may not
   unilaterally override. The owner declassified them the same day; headers were replaced with MIT
   headers before the files were included.
4. **2026-07-12, later:** `PF-DOC-013` (Claude/Cody-P) reviewed whether the still-unreleased
   MillerRabinEngine (TS-006/PC-003) should also be released, and correctly identified that BPSW is
   a 46-year-old published algorithm with "near-zero secret value."
5. **2026-07-12:** Owner ruling `PF-DOC-014` — scope PrimeForge back down to the free/give-it-away
   2010 mission; MillerRabin (TS-006/PC-003) and the QR-cert integration (PC-002) stay private and
   unpushed; PC-001 provisional patent **deliberately declined** (owner fully informed of the
   2027-07-12 US grace-period deadline); relicense MIT → Apache 2.0 going forward.
6. **2026-07-13:** Apache 2.0 relicense merged to public master (commit `243c2d3`). Confirmed
   present in the repo today (`NOTICE`, `LICENSE`, SPDX headers).
7. **Current source tree (verified this pass):** a full grep of the master branch for
   `trade secret|proprietary|confidential` in source files returns **zero matches**. The disclosure
   is real, complete, and not reversible.

**Bottom line the owner should not have to re-derive:** TS-001 through TS-005 and the PC-001
combination are **permanently, irrevocably public**. No later document, ruling, or repo change can
undo this — it is a one-way door (archive.org, Software Heritage, forks). Any doc that still
describes these as "proprietary" or "trade secret" is simply wrong as of 2026-07-12 and should be
corrected or retired, not treated as a live protection.

---

## 2. Item-by-item classification

### Item 1 — PC-001: Thermally-governed parallel prime generation system (the 3-component combination: thermal governor + LEB128 gap encoding + sequence-reordering consumer)

**Current label in docs:** `PF-DOC-007` — "PATENT CANDIDATE — NOT YET FILED" → corrected in v1.1.0 to
"publicly disclosed 2026-07-12; owner declined to file (PF-DOC-014 §2.4)."

**Independent classification: PATENTABLE-CANDIDATE (moot in practice — owner declined).**
- §101 (Alice): this is arguably *not* a pure abstract idea — it's a system with concrete technical
  implementation (hardware temperature sensor reads, dynamic thread-pool adjustment, a specific byte
  encoding, an ordering buffer), more like a claimed improvement to computer/system functionality
  (sustained throughput, storage density) than an abstract "organize information" claim. That's the
  more defensible fact pattern under Alice, not a slam dunk either way — a real attorney would need
  to draft claims and test them.
- §102/§103 (novelty/non-obviousness): **the public OSS release on 2026-07-12 is itself the
  novelty-destroying disclosure.** Under 35 U.S.C. §102(b)(1), the inventor's own disclosure starts a
  12-month US grace period (**expires 2027-07-12**) — technically still filable domestically, but
  **most foreign jurisdictions have no such grace period, so foreign patent rights are already
  permanently lost** regardless of what happens next. This is exactly the OSS-vs-protection tension
  the task asked to flag explicitly, and PrimeForge's own docs (`PF-DOC-007` v1.1.0, `PF-DOC-013`,
  `PF-DOC-014`) already flag it correctly and specifically.
- **Owner has already ruled**: deliberately declined to file, fully informed of the deadline
  (`PF-DOC-014` §2.4, §1 reasoning: no remaining commercial moat once the free dataset is also
  public). This audit does not second-guess that business call — it's the owner's to make and was
  made with the facts in front of him. It is recorded here only so it's not silently forgotten before
  2027-07-12 in case a future owner wants to revisit **domestic-only** protection.
- **Individually**, none of the three sub-components is novel: segmented Sieve of Eratosthenes (240
  BC), closed-loop thermal/thermal-aware throttling (well-established control-systems technique, and
  arguably close to prior art like Intel Turbo Boost/AMD Precision Boost concepts even if not
  identical), LEB128 (a standard IETF/DWARF/WebAssembly/protobuf encoding, not BeltUp's invention),
  and reorder buffers for out-of-order parallel streams (a classic technique — TCP reassembly,
  MapReduce shuffle). `PF-DOC-007` Section 5 and `PF-DOC-010` §2.4 already say this correctly — "the
  combination is the claim," not the parts. That framing holds up.

**Confidence:** Medium-high on the OSS-disclosure/grace-period facts (well-settled patent law).
Low-medium on whether the combination would actually survive an Alice/obviousness challenge if
someone did file — that needs an actual patent attorney's claim drafting, not this audit.

---

### Item 2 — TS-001 through TS-005 (SegmentedSieveEngine, ThermalGovernor, LEB128 gap-encoding writer, SQLite coordinator, sequence-reordering consumer)

**Current label:** `PF-DOC-007` v1.1.0 — "DISCLOSED — no longer a trade secret" (correct, already
self-corrected).

**Independent classification: TRADE-SECRET STATUS IS NOW IMPOSSIBLE.** Trade secret protection
requires ongoing secrecy (UTSA/DTSA) — public GitHub disclosure under an OSS license destroys it
irrevocably and immediately, with no cure. This is not a close call. The register already reflects
this correctly. **COPYRIGHT-ONLY** now applies instead: BeltUp LLC still owns copyright in the
original expression (the code itself), automatically, since creation — but the Apache 2.0 license
terms are what actually govern anyone else's right to use/modify/redistribute it now, regardless of
BeltUp's continued copyright ownership. Owning the copyright on Apache-licensed code does not let
BeltUp retroactively restrict what it already granted; it only lets BeltUp keep using/relicensing its
*own* future contributions and pursue infringement if someone violates the Apache terms (e.g., strips
attribution).

**Confidence:** High. This is settled trade-secret law, not a close judgment call.

---

### Item 3 — TS-006 / PC-003: MillerRabinEngine (BPSW cryptographic prime generator)

**Current label:** `PF-DOC-007` — "TRADE SECRET" (TS-006) / "PATENT CANDIDATE" (PC-003), status:
built, unpushed, stays private per `PF-DOC-014` §2.2.

**Independent classification: TRADE-SECRET-CANDIDATE (weak) / LIKELY-NOT-PATENTABLE-AS-ASSUMED (for
patent purposes).**
- **Patent:** BPSW (Baillie-PSW, Miller-Rabin + strong Lucas) is a **published 1980 algorithm** —
  this audit independently confirms `PF-DOC-013`'s own finding: there is no novelty here to file on.
  §102 prior art (the 1980 papers themselves, decades of implementations in OpenSSL, GMP, sympy)
  defeats any claim on the algorithm itself. `PF-DOC-004`'s implementation spec is textbook BPSW with
  FIPS 186-5 witness counts — a well-known standard, not an invention. **Not patentable, full stop,
  independent of the disclosure question.** `PF-DOC-013`'s "near-zero secret value" conclusion is
  independently confirmed correct by this audit.
- **Trade secret:** technically still meets the bare elements (unpublished, some effort taken to keep
  it confidential — unpushed branch, `RESTRICTED` classification) so a formal trade-secret claim
  isn't legally *impossible* the way TS-001–005's now is. But its practical value as a secret is very
  low: `PF-DOC-013` itself documents that "a competent developer reproduces it in a day from public
  literature" — which cuts hard against the "derives independent economic value from not being
  generally known" element trade-secret law actually requires (UTSA §1(4)). This audit agrees with
  that self-assessment; it is not overturning it, just independently confirming it holds up.
- The owner's actual reason for keeping it private (`PF-DOC-014`, `PF-DOC-013` §3.4) isn't secrecy
  value at all — it's a security-posture/roll-your-own-crypto liability concern about *using* it for
  BeltUp Online's certificate keys. That's a sound engineering reason to not deploy it internally, but
  it's a different rationale than "protect a trade secret," and the doc set is honest about that
  distinction, which is good practice.

**Confidence:** High on non-patentability (published prior art is unambiguous). Medium on the
trade-secret-value characterization (a judgment call about what "not generally known" means in
practice, not a bright-line legal question).

---

### Item 4 — PC-002: Prime-Seeded Composite QR Certificate System (cross-referenced only)

**Current label:** `PF-DOC-007` — "PATENT CANDIDATE — GATE: CERT_QR_GATE (do not disclose)."

**Classification: OUT OF SCOPE FOR THIS AUDIT — flagged, not assessed.** PC-002's actual substance
(the three-key composite QR Truth certificate system) lives in BeltUp Online's own documentation, a
different repo. Per this session's lane discipline (PrimeForge-repo-only scope, cross-project reads
require explicit owner instruction and stay read-only even then), this audit did not open BeltUp
Online's docs and takes no position on PC-002's merits. **What this audit can say from PrimeForge's
own docs alone:** PC-002 depends on integrating with PrimeForge's MillerRabinEngine (TS-006/PC-003)
for key generation, and `PF-DOC-013` §3.4 flags a real technical concern independent of IP status —
sourcing production certificate key material from an in-house, unaudited prime generator instead of a
vetted crypto library (`System.Security.Cryptography`, OpenSSL) is a security liability that would be
flagged in any security review, separate from whatever its patent/trade-secret status turns out to
be. If PC-002 is to be evaluated for patentability, that has to happen in BeltUp Online's own IP audit
with someone actually looking at the full certificate-system claim, not PrimeForge's engine alone.

**Confidence:** N/A — explicitly out of scope, not assessed on the merits.

---

### Item 5 — ConsensusMillerRabinEngine / `IPrimalityVoter` weighted-voting design (`PF-DOC-004`, "Consensus Primality Engine" note)

**Current label:** Document header says `RESTRICTED`; body says explicitly **"Why This Is
Protectable IP"** and recommends adding it to the cross-project `BU-LEGAL-IP-001` portfolio doc.

**Independent classification: LIKELY-NOT-PATENTABLE-AS-ASSUMED, and this is the strongest
Gemini-suspicion flag in the repo (see Section 3).**
- This design was **never built** — confirmed by this audit: no `ConsensusMillerRabinEngine.cs` or
  `IPrimalityVoter.cs` exists anywhere in the repo or the worktree branch (only the plain
  `MillerRabinEngine.cs`, which does not use a voting architecture). It is a proposal document, not a
  shipped invention.
- The core claim — reuse ViralDecay's "R2–R9 consensus classifier" voting-with-veto pattern in a
  second math domain, and treat that reuse itself as "one IP claim covers both" — is a weak patent
  argument on its face. **Weighted multi-classifier ensemble voting with a veto/override rule is a
  well-established, decades-old machine-learning and systems pattern** (ensemble classifiers, cascade
  classifiers, veto-based intrusion-detection systems, N-version programming). Applying a known
  ensemble-voting pattern to a second problem domain (primality testing instead of regime
  classification) is very likely an obviousness (§103) problem even before reaching novelty — "apply
  a known technique to a new but analogous domain" is close to the textbook example of an obvious
  combination post-*KSR v. Teleflex* (2007) (not independently re-verified this pass — **NOT
  VERIFIED**, flagged as a legal citation this audit did not re-fetch primary text for, but it is a
  well-known, widely-cited holding).
- The individual "voters" proposed (trial division, Miller-Rabin, Baillie-PSW/Lucas) are themselves
  all decades-old published algorithms — no novelty there either.
- **This audit's honest assessment: this reads as a template-generated "why this is protectable"
  section bolted onto a reasonable engineering note, not a claim that would survive attorney review.**

**Confidence:** Medium-high that this specific "protectable IP" framing would not hold up; genuinely
uncertain (this is not a lawyer's opinion) whether *any* narrower claim buried in here could survive —
that would need an actual attorney's read, not this audit's.

---

### Item 6 — "One architecture, many domains" cross-project claim (`IPrimeEngine`/`IPrimeStore`/`ICoordinator` == ViralDecay's `ILinkMetricsSource`/sweep-observer pattern; `PF-DOC-002` §3)

**Current label:** `PF-DOC-002` §3 — "The `IPrimeEngine` contract pattern is the same design
philosophy as `ILinkMetricsSource` in ViralDecay. **One IP claim covers both.**"

**Independent classification: PUBLIC-DOMAIN / NOT-PROTECTABLE, and the doc set's own better
instincts already say so elsewhere.** A plugin/contract architecture where a component implements an
interface so implementations are swappable is the **Strategy design pattern** (Gang of Four, 1994) —
one of the best-known, most generic patterns in all of software engineering. `PF-PLAN-001` §2.1
already gets this right in its own words: *"The contract itself is not the IP — the implementations
are."* That is the correct legal instinct (idea/expression dichotomy — 17 U.S.C. §102(b), *Baker v.
Selden* — an architecture/method-of-organization is not itself protectable; only a particular
creative expression of it is, and even then only against literal/substantial copying, not against
someone independently building a similar plugin interface). `PF-DOC-002` §3's "one IP claim covers
both" language contradicts `PF-PLAN-001`'s own correct framing and should not be relied on.

**Confidence:** High. Idea/expression and the genericness of the Strategy pattern are well-settled;
this is not a close call.

---

### Item 7 — Distributed Compute Protocol / RangeCoordinatorService / credit system (`PF-DOC-006`)

**Current label:** `RESTRICTED — TRADE SECRET`; status PARKED per `PF-DOC-014`.

**Independent classification: PUBLIC-DOMAIN / NOT-PROTECTABLE as a concept, TRADE-SECRET-CANDIDATE
only for specific unreleased implementation details (moot — nothing built yet).** Range-based work
distribution with a central coordinator handing out `[lo, hi)` segments to workers, verification via
independent re-computation, and a credit/reward ledger is architecturally identical to the
**public, decades-old GIMPS/BOINC volunteer-computing model** — the doc even says so itself ("Same
model as GIMPS with a commercial API layer," `PF-DOC-008` v1.2 §5). Nothing here is a secret; it's a
well-documented pattern in the distributed-computing literature. No code implementing this exists yet
in the repo (confirmed — no `RangeCoordinatorService`, `NetworkStore` files found), so there is
nothing concrete to protect as either trade secret or patent candidate at this time regardless.

**Confidence:** High that the pattern itself is not protectable; the point is moot anyway since it's
unbuilt and parked.

---

### Item 8 — White paper claims of "proprietary" status for now-disclosed components (`PF-DOC-008` v1.0, v1.1, v1.2)

**Current label:** Each version's own header already marks it `PARKED — DO NOT PUBLISH`, but the
**body text of all three versions still asserts, in Section 8:** *"The high-performance segmented
sieve engine, thermal governor, and Miller-Rabin cryptographic engine are proprietary BeltUp LLC
technology"* — this is now **factually false** for the sieve and thermal governor (both disclosed
2026-07-12, Apache 2.0) and was already an aspirational/future claim for MillerRabin even when
written.

**Independent classification: DOCUMENT-LEVEL CONTRADICTION — this is exactly the load-bearing
tension the audit task asked to surface, found live and un-flagged inside the doc bodies themselves
(only the headers were updated, not the text).** `PF-DOC-015`'s disposition table does correctly mark
all three white paper versions "DO NOT PUBLISH — pricing + proprietary claims contradict ruling;
rewrite + Section 7 gate required first" — so the *header-level* risk (accidentally publishing this)
is already caught. But the documents themselves, read as artifacts, **still contain an affirmatively
false proprietary-status claim about publicly-released code**, sitting on Drive under three different
filenames. This is worth fixing (or clearly retiring/marking superseded) independent of the "do not
publish" gate, because a future reader — human or AI — skimming the body text without checking the
header status line could easily repeat the false "proprietary" claim elsewhere. Recommend either
deleting the stale v1.0/v1.1 (superseded by v1.2, itself already gated) or adding an explicit inline
correction, not just a header note.

**Confidence:** High — this is a direct textual contradiction against `PF-DOC-007` v1.1.0's own
disclosure log, verifiable by reading both documents side by side (done in this pass).

---

### Item 9 — `PF-DOC-012` §3, Layer 3 ("RESERVED — Protected IP — TRADE SECRET": thermal governor + gap encoding + sequence reordering, CUDA engine, distributed coordinator, cert integration)

**Current label:** `PF-DOC-012` (created 2026-06-28, status "ACTIVE — FOUNDATIONAL," not updated
since) still lists the thermal governor + gap encoding + sequence-reordering combination as
`TRADE SECRET` in its Layer-3 model.

**Independent classification: STALE — SAME CONTRADICTION AS ITEM 8, not previously flagged.**
`PF-DOC-015`'s document-disposition table says of `PF-DOC-012`: "Mission section stands; commercial
Layer-2 void" — it corrects Layer 2 (the paid API) but **does not mention that Layer 3's
"trade secret" labeling for the thermal governor/gap-encoding/reordering combination is now equally
wrong**, since those specific items are the ones disclosed on 2026-07-12. This is a genuine gap this
audit adds on top of the prior self-correction pass: `PF-DOC-015` fixed the commercialization-status
contradiction in `PF-DOC-012` but missed the IP-status contradiction in the same document. The CUDA
engine and distributed coordinator pieces of Layer 3 are separately still-accurate (CUDA kernel source
was withheld per `RELEASE-REVIEW.md` §2 initially but then also declassified/shipped per the same
review's "GO" update — **worth an explicit re-check**: this audit did not find CUDA kernel source
under a trade-secret header in the current tree, and the README documents the CUDA experiment
publicly, so Layer 3's CUDA claim also appears stale, not just the thermal/gap/reorder claim).

**Confidence:** High that the specific line items named are now inaccurate; medium on whether anyone
downstream has actually relied on this stale document since — no evidence found either way.

---

### Item 10 — `PrimeNumberGenerator2010/README.md` and `RECONSTRUCTION.md`: "a separate proprietary engine developed by BeltUp LLC" (referring to the full prime dataset's generation)

**Current label:** Not explicitly labeled, but the phrase "proprietary engine" appears in both files,
describing the engine that produced the published prime dataset.

**Independent classification: STALE PUBLIC-FACING CLAIM — new finding, not previously caught.** Both
files predate the 2026-07-12 disclosure (`RECONSTRUCTION.md` dated 2026-06-29; `README.md` undated
but part of the same pre-disclosure batch) and describe the sieve engine that generated the dataset as
"a separate proprietary engine." That engine (`SegmentedSieveEngine`) has been public and Apache
2.0-licensed since 2026-07-12. **This is a live, already-public GitHub repo** (per `RELEASE-REVIEW.md`
§1, `PrimeNumberGenerator2010` is `github.com/BeltUp-LLC/PrimeNumberGenerator2010`, a real public
sibling repo, present here only as a local working copy) — meaning this false "proprietary" claim is
plausibly sitting in front of the public right now, not just in an internal draft. **Recommend this be
corrected in the actual public `PrimeNumberGenerator2010` repo** (out of scope for this audit to edit,
since that's a separate repo under lane discipline — flagging for the owner/PM to route there) to
say the engine is now open source (Apache 2.0) rather than proprietary.

**Confidence:** High that the text is stale/inaccurate as written; this audit did not verify what the
*live* public GitHub copy of `PrimeNumberGenerator2010` currently says (only the local working copy
inside this repo checkout), so treat the "plausibly public right now" part as **NOT VERIFIED** against
the actual github.com page — worth a two-minute check before treating it as urgent.

---

### Item 11 — SBIR Phase I draft (`PF-DOC-010`)

**Current label:** `SHELVED — do not submit` (already correctly gated, per its own header and
`PF-DOC-015`'s disposition table).

**Independent classification: Correctly shelved; underlying novelty claims are the same as Item 1/5
and don't independently change anything.** The abstract calls the system "novel," and §2.4
"Innovation" repeats the same "combination, not the individual pieces" framing as `PF-DOC-007` —
consistent with this audit's Item 1 analysis, not overclaiming beyond it. No new issue found here
beyond what's already gated. One thing worth double-checking with an actual grants specialist if this
is ever revived: SBIR/NSF reviewers sometimes weight "IP protection posture" in scoring, and this
draft's pre-submission checklist still lists "File provisional patent (PC-001) before submission" as
an action item — which is now moot given the owner's deliberate-decline ruling, so the checklist item
itself is stale, not just the overall submission-readiness gate.

**Confidence:** High that the gate is correctly applied; this is a low-priority item since it's
already shelved.

---

### Item 12 — Source code copyright register (`PrimeForge.Core`, `.Console`, `.Api`, `.Native`, all `PF-DOC-*` documents)

**Current label:** `PF-DOC-007` Section 4 — "Copyright Register," automatic, BeltUp LLC.

**Independent classification: COPYRIGHT-ONLY — straightforward, no real dispute.** Original source
code and original written documents are automatically copyrighted to their author/employer under 17
U.S.C. §102(a) from the moment of fixation; no registration is required for the right to exist (though
registration strengthens remedies — `PF-DOC-007` Section 7 item 7 already notes this correctly as
optional). The one thing worth restating plainly for the owner: **for everything now shipped under
Apache 2.0, BeltUp LLC's copyright ownership does not override the license it already granted** — the
public can use, modify, and redistribute the Apache-licensed code under Apache's terms regardless of
who owns the underlying copyright. Copyright ownership and license-granted usage rights are two
different things, and conflating them (owning the copyright ≠ being able to restrict already-granted
usage) would be a mistake if it ever came up.

**Confidence:** High — this is basic, well-settled copyright law.

---

### Item 13 — Verified benchmark numbers, prime datasets, π(n) values

**Current label:** Not claimed as IP anywhere; treated as verified mathematical facts.

**Independent classification: PUBLIC-DOMAIN / NOT-PROTECTABLE, correctly untouched by any doc.**
Mathematical facts (π(10¹²) = 37,607,912,018, known Carmichael numbers, etc.) and raw benchmark
measurements are not copyrightable or patentable subject matter — facts and the results of applying
known formulas are excluded from copyright under *Feist v. Rural Telephone*, 499 U.S. 340 (1991)
(idea/fact exclusion). No document tries to claim otherwise; flagged here only for completeness since
the audit was asked to be thorough, not because anything is wrong.

**Confidence:** High.

---

## 3. Gemini-suspicion flags

The owner specifically asked for content suspected of Gemini origin to get extra scrutiny, since
Gemini has been observed to fabricate claims, push toward non-patentable filings, and sometimes
casually expose real trade secrets. **Every `PF-DOC-*` file reviewed in this audit carries an explicit
"Drafted by Claude (Anthropic)" or "Drafted by Claude (Cody-P v1)" attribution line at its footer**
*except two*, both flagged below. This audit cannot prove Gemini authorship (no tool access to check
authorship metadata beyond what's in the files), but the *absence of the standard attribution stamp*,
combined with content-level red flags, is independently suspicious enough to flag on its own terms per
the owner's directive — labeled **NOT VERIFIED** as to actual authorship, but real as to the content
risk regardless of who wrote it.

1. **`PF-DOC-004` "Consensus Primality Engine — Architecture Note & IP Capture"** (Item 5 above) —
   **no drafter attribution line at all** (every other document in the set has one); closes with
   `© BeltUp LLC / LW LLC 2026` (the "LW LLC" variant appears in exactly two documents in the whole
   set — this one and `PF-DOC-001` — and is not explained anywhere; every other document uses plain
   `© BeltUp LLC`). Content-wise, it has the exact shape the owner described as a Gemini failure mode:
   an assertive **"Why This Is Protectable IP"** section reasoning from a generic, well-known ML
   pattern (weighted ensemble voting) to a confident patentability conclusion, without engaging any
   prior-art search for ensemble/voting classifier architectures at all (contrast this with
   `PF-DOC-007`/`013`, which *do* cite specific prior art — Prime95, CUDASieve, OpenSSL — before
   reaching a conclusion). **Recommend: treat this document's "protectable IP" claim as unverified
   and unreliable until independently re-derived or an attorney reviews it; do not add it to
   `BU-LEGAL-IP-001` as PF-DOC-004 itself recommends, without that re-derivation happening first.**

2. **`PF-DOC-002` §4, "What the Other Agent (Gemini/Webb) Discussed"** — this section **explicitly
   names Gemini** as having independently explored "RSA token generation" and "other cryptographic
   signatures" ideas that then fed directly into this document's own §2.1 commercial-path
   recommendation and, downstream, into the MillerRabinEngine build and the `PF-DOC-004` consensus
   note's cryptographic framing. This is the clearest direct evidence in the repo that Gemini-sourced
   ideation shaped later PrimeForge documents. `PF-DOC-002` itself does carry a Claude attribution
   line, so this isn't a claim that the whole document is Gemini-authored — but the specific ideas
   attributed to "the other agent" in §4 should be treated as **unverified, externally-sourced input**
   that happened to get folded into a BeltUp-attributed strategy document without separate scrutiny.

**Nothing else in the reviewed set showed comparable red flags.** The bulk of the `PF-DOC-*` series
(001, 003 [not fully re-read this pass], 004-MillerRabin-spec, 005, 006, 007, 008, 010, 011, 013, 014,
015) is Claude-attributed, cites specific prior art before making claims, and — notably — is where
the entire disclosure-incident self-correction (Section 1 above) actually happened. That self-audit
quality is a meaningfully different signal than the two documents flagged here.

---

## 4. Summary of the OSS-release-vs-claimed-protection tension (the specific thing this audit was told to flag explicitly)

**The tension is real, it already happened once at scale (Item 1/2, TS-001–005 + PC-001, fully
resolved by the owner's own ruling), and it has two smaller un-resolved echoes still sitting in the
doc set (Items 8, 9, 10) where document *text* still asserts "proprietary"/"trade secret" for
components that are now permanently, irrevocably public.** None of the three remaining echoes are
live business risks — none are scheduled for publication, and `PF-DOC-015`'s disposition table already
gates the ones that matter most (the white papers) from being published as-is. But they are
**factually false statements sitting in the project's own documentation**, which is exactly the kind
of thing that causes a future agent (or a future attorney handed this document set) to repeat a false
claim confidently. Recommend a cleanup pass on Items 8, 9, and 10 specifically, independent of
whatever else comes out of the broader BeltUp-wide audit.

---

## 5. Executive Summary Table

| # | Item | Current label in docs | Independent classification | Confidence | Why |
|---|---|---|---|---|---|
| 1 | PC-001 — thermal governor + gap encoding + sequence-reordering combination | Patent candidate, not filed → corrected to "disclosed, owner declined to file" | PATENTABLE-CANDIDATE (moot — owner declined; US grace period to 2027-07-12 only, foreign rights already lost) | Medium-high (disclosure facts); low-medium (would it survive Alice/obviousness) | OSS release 2026-07-12 is a novelty-destroying public disclosure; combination-not-parts framing is legally sound; owner's decline is informed and final |
| 2 | TS-001–005 (sieve, thermal governor, gap writer, SQLite coordinator, reordering consumer) | "DISCLOSED — no longer a trade secret" (v1.1.0, correct) | TRADE-SECRET STATUS NOW IMPOSSIBLE; COPYRIGHT-ONLY remains, subject to Apache 2.0 grant | High | Public OSS disclosure irrevocably destroys trade secret status; confirmed zero proprietary headers remain in current source tree |
| 3 | TS-006/PC-003 — MillerRabinEngine (BPSW) | Trade secret, stays private (owner ruling) | LIKELY-NOT-PATENTABLE (published 1980 algorithm); TRADE-SECRET-CANDIDATE (weak — low actual secret value per its own internal review, confirmed by this audit) | High (non-patentability); Medium (trade secret value) | BPSW is 46-year-old public prior art; owner's stated reason for privacy is security posture, not secrecy value |
| 4 | PC-002 — QR certificate integration | Patent candidate, gated, undisclosed | OUT OF SCOPE — not assessed (lives in BeltUp Online, different repo, lane discipline) | N/A | Cross-project; flagged not audited |
| 5 | ConsensusMillerRabinEngine / IPrimalityVoter design | "Why This Is Protectable IP" | LIKELY-NOT-PATENTABLE-AS-ASSUMED | Medium-high | Never built; generic, well-known ensemble-voting ML pattern applied to a second domain — weak novelty/obviousness case; top Gemini-suspicion flag |
| 6 | "One IP claim covers both" — IPrimeEngine/ILinkMetricsSource architecture reuse | Claimed shared IP asset (PF-DOC-002 §3) | PUBLIC-DOMAIN / NOT-PROTECTABLE | High | Generic Strategy design pattern (1994); contradicts the doc set's own correct framing elsewhere ("the contract is not the IP") |
| 7 | Distributed compute protocol / RangeCoordinatorService / credits | RESTRICTED — TRADE SECRET, parked | PUBLIC-DOMAIN / NOT-PROTECTABLE (concept); nothing built to protect | High | Architecturally identical to public GIMPS/BOINC volunteer-computing model, admitted in the doc itself |
| 8 | White paper "proprietary" claims for sieve/thermal governor/MillerRabin (v1.0/1.1/1.2 body text) | Header-gated DO NOT PUBLISH; body text still says "proprietary" | STALE / FACTUALLY FALSE as written for sieve + thermal governor | High | Direct contradiction of PF-DOC-007 v1.1.0's own disclosure log; header gate catches publication risk but not the false claim itself |
| 9 | PF-DOC-012 §3 Layer 3 "TRADE SECRET" listing (thermal governor, gap encoding, reordering, CUDA) | Still labeled TRADE SECRET, doc not updated since 2026-06-28 | STALE — same contradiction as #8, not previously caught by PF-DOC-015's own review | High | PF-DOC-015 fixed Layer 2's commercial-status contradiction but missed Layer 3's IP-status contradiction in the same document |
| 10 | "Separate proprietary engine" claim in PrimeNumberGenerator2010 README/RECONSTRUCTION.md | Unlabeled, pre-disclosure text | STALE PUBLIC-FACING CLAIM | High (text is stale); Not Verified (whether live GitHub copy matches) | Predates 2026-07-12 disclosure; describes now-Apache-2.0 engine as proprietary; possibly live on a real public repo right now |
| 11 | SBIR Phase I draft | SHELVED — do not submit | Correctly shelved; no new issue | High | Consistent with Item 1's framing; one stale checklist line (file PC-001 provisional) noted, low priority |
| 12 | Source code / document copyright register | Automatic, BeltUp LLC | COPYRIGHT-ONLY | High | Standard 17 U.S.C. §102(a); Apache 2.0 grant governs actual reuse rights regardless of ownership |
| 13 | Benchmark numbers, π(n) values, prime datasets | Not claimed as IP | PUBLIC-DOMAIN / NOT-PROTECTABLE | High | Facts and mathematical results are excluded from copyright (Feist); not claimed otherwise anywhere |

---

## Standing disclaimer

*This is informational research, not a legal opinion, and was not prepared or reviewed by a licensed
attorney. Nothing here should be treated as a final determination that any specific practice, claim,
or classification is correct as a matter of law. Real reliance on these conclusions for a business,
filing, or disclosure decision should be reviewed by a licensed attorney — the same standard the
`legal-research` skill and the original audit task both require before any filing or disclosure
decision is made based on this document.*

---

*Authored-By: Claude (Sonnet 5) · Surface: Claude Code · Session: 10c474d9-6541-4d82-9da2-2fc88b5477fa · Date: 2026-07-23 16:00 CT · © BeltUp LLC*
