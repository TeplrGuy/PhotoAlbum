## Rulebook Compliance

This maps the supplied rules to proposed tasks, not to completed implementation
or verified target compatibility. The conditional .NET Framework comparison is
not applicable to this .NET 9 solution and is recorded as NOT COVERED.

| Rulebook | Rule | Status | Task |
|----------|------|--------|------|
| charter.md | Evidence-first, application-specific decisions | ✅ COVERED | 001, 003, 004, 005 |
| charter.md | Preserve behavior; recommendations do not authorize changes | ✅ COVERED | 001–005 |
| charter.md | Respect owner strategy and limit targets to .NET | ✅ COVERED | 001 |
| charter.md | Identify projects/dependencies and classify evidence gaps | ✅ COVERED | 001, 005 |
| charter.md | Order work; include risks, rollback and measurable acceptance | ✅ COVERED | 001–005; plan acceptance and rollback |
| charter.md | Review and approve before execution | ✅ COVERED | 001–005 |
| policies.md | NET-01: enumerate scope and per-project compatibility table | ✅ COVERED | 001 |
| policies.md | NET-01: runtime, SDK, API, dependency, configuration, database and hosting evidence | ✅ COVERED | 001, 004, 005 |
| policies.md | NET-01: severity, scanner/language coverage and explicit scan status | ✅ COVERED | 001, 005 |
| policies.md | NET-01: do not infer compatibility from cloud findings or target alone | ✅ COVERED | 001 |
| policies.md | NET-03: audit direct/transitive NuGet dependencies with advisory severity | ✅ COVERED | 005 |
| policies.md | NET-03: findings remain debt until update and same audit passes | ✅ COVERED | 005 |
| policies.md | NET-03: no suppression; owner-approved exceptions with scope and review date | ✅ COVERED | 005 |
| policies.md | NET-03: do not claim complete .NET CVE coverage from unsupported scanner | ✅ COVERED | 005 |
| policies.md | NET-04: preserve behavior, test before/after, report commands and counts | ✅ COVERED | 001–005; plan acceptance |
| policies.md | NET-04: build and test after each approved code change | ✅ COVERED | 001–005; plan acceptance |
| policies.md | NET-04: actual nonproduction SQL provider or report gap | ✅ COVERED | 004 |
| policies.md | NET-04: authorized performance testing with thresholds and guardrails | ✅ COVERED | 004 |
| policies.md | NET-04: test health, startup, errors and telemetry; no sensitive logs | ✅ COVERED | 003, 004 |
| policies.md | NET-05: explicit strategy and separate runtime, hosting and refactoring | ✅ COVERED | 001–004; plan overview |
| policies.md | NET-05: ordered tasks, dependencies, risks, rollback and criteria | ✅ COVERED | 001–005; plan acceptance and rollback |
| policies.md | NET-05: review plan and skill references; separate execution approval | ✅ COVERED | 001–005; plan execution |
| policies.md | NET-05: no unauthorized cloud changes, deployment, publication or push | ✅ COVERED | 001–005; plan overview |
| targets.md | NET-02: evaluate .NET 10 LTS and runtime/hosting compatibility | ✅ COVERED | 001 |
| targets.md | NET-02: compare .NET Framework replatform and modernization paths | ❌ NOT COVERED | - (not applicable) |
| targets.md | NET-02: replatform-only preserves supported runtime, architecture and data; approve scope expansion | ✅ COVERED | 001, 004; plan compatibility evidence |
| targets.md | NET-02: evidence-led refactor preserves contracts/data and is tracked separately | ✅ COVERED | 002–004 |
| targets.md | NET-02: record candidate TFM and hosting, not execution approval | ✅ COVERED | 001; plan compatibility evidence |

**COVERED: 27/28  ·  VIOLATED: 0/28  ·  NOT COVERED: 1/28**
