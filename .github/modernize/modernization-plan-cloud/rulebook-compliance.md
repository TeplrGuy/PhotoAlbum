## Rulebook Compliance

The statuses map the proposed tasks to the attached rulebook, not to completed
implementation or a passed .NET 10 compatibility assessment.

| Rulebook | Rule | Status | Task |
|----------|------|--------|------|
| charter.md | Evidence-first, application-specific decisions and preserve behavior | ✅ COVERED | 001, 002, 003, 004 |
| charter.md | Apply targets only to .NET projects, respect strategy and report gaps | ✅ COVERED | 001 |
| charter.md | Ordered, measurable plan with risks, rollback and approval before execution | ✅ COVERED | 001–005 |
| targets.md | NET-02: Evaluate .NET 10, SDK, platform, APIs, packages and hosting | ✅ COVERED | 001 |
| targets.md | NET-02: Compare .NET Framework migration and Windows replatform | ❌ NOT COVERED | - (no .NET Framework project in this solution) |
| targets.md | NET-02: Replatform-only runtime/data preservation and scope approval | ❌ NOT COVERED | - (this plan includes an upgrade, not replatform-only) |
| targets.md | NET-02: Evidence-based refactor preserves contracts and data | ✅ COVERED | 002, 003, 004 |
| targets.md | NET-02: Record candidate TFM and hosting, not authorization | ✅ COVERED | 001 |
| policies.md | NET-01: Enumerate scope and compatibility table per project | ✅ COVERED | 001 |
| policies.md | NET-01: Domain, severity, scanner coverage and evidence status | ✅ COVERED | 001 |
| policies.md | NET-01: Do not infer detailed compatibility from cloud findings alone | ✅ COVERED | 001 |
| policies.md | NET-03: Direct/transitive NuGet audit with advisory and severity evidence | ✅ COVERED | 005 |
| policies.md | NET-03: Remediate and rerun audit; exceptions require owner approval | ✅ COVERED | 005 |
| policies.md | NET-03: Do not claim complete .NET CVE coverage from unsupported scanning | ✅ COVERED | 005 |
| policies.md | NET-04: Before/after behavior tests, builds, commands and counts | ✅ COVERED | 001–005 |
| policies.md | NET-04: Real nonproduction database provider for provider-specific claims | ✅ COVERED | 003 |
| policies.md | NET-04: Authorized nonproduction performance tests and guardrails | ✅ COVERED | 004 |
| policies.md | NET-04: Health, startup, error handling and safe telemetry | ✅ COVERED | 004 |
| policies.md | NET-05: Separate runtime, hosting and refactoring scope | ✅ COVERED | 001–004 |
| policies.md | NET-05: Ordered dependencies, risks, rollback, criteria and skill review | ✅ COVERED | 001–005 |
| policies.md | NET-05: Stop for approval; no unauthorized deployment or cloud changes | ✅ COVERED | 001–005 |

**COVERED: 19/21  ·  VIOLATED: 0/21  ·  NOT COVERED: 2/21**
