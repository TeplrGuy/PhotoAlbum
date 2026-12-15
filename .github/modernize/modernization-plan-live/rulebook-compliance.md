## Rulebook Compliance

| Rulebook | Rule | Status | Task |
|----------|------|--------|------|
| charter.md | Evidence-first, preserve behavior, proposals only | ✅ COVERED | 001 |
| charter.md | .NET scope and owner strategy; no non-.NET targets | ✅ COVERED | 001 |
| charter.md | Assess behavior, compatibility and dependencies; missing evidence is a gap | ✅ COVERED | 001 |
| charter.md | Identify every project, analysis domain, tool and evidence status | ✅ COVERED | 001 |
| charter.md | Ordered work, risks, rollback, measurable acceptance and approval | ✅ COVERED | 001, 002 |
| targets.md | NET-02: Evaluate runtime, SDK, platform, workloads, APIs, packages and hosting | ✅ COVERED | 001 |
| targets.md | NET-02: Compare .NET Framework paths and flag blockers when applicable | ❌ NOT COVERED | - (no .NET Framework project) |
| targets.md | NET-02: Preserve supported runtime, architecture and data for replatform-only | ❌ NOT COVERED | - (runtime upgrade, not replatform-only) |
| targets.md | NET-02: Evidence-led refactors, preserve contracts and data, track separately | ❌ NOT COVERED | - (no refactor proposed) |
| targets.md | NET-02: Record proposed TFM and hosting as candidates only | ✅ COVERED | 001 |
| policies.md | NET-01: Enumerate complete scope and compatibility evidence per project | ✅ COVERED | 001 |
| policies.md | NET-01: Report relevant domains, severity, scanner coverage and gaps accurately | ✅ COVERED | 001 |
| policies.md | NET-01: Do not infer detailed compatibility from cloud readiness or target alone | ✅ COVERED | 001 |
| policies.md | NET-03: NuGet direct/transitive audit, package/advisory/severity evidence | ✅ COVERED | 002 |
| policies.md | NET-03: Findings remain open until remediation and repeat audit | ✅ COVERED | 002 |
| policies.md | NET-03: No suppression; owner-approved exceptions | ✅ COVERED | 002 |
| policies.md | NET-03: Do not claim unsupported Modernize CLI .NET security coverage | ✅ COVERED | 002 |
| policies.md | NET-04: Meaningful before/after behavior tests, exact commands and counts | ✅ COVERED | 001, 002 |
| policies.md | NET-04: Actual isolated SQL Server for provider claims or report gap | ✅ COVERED | 001 |
| policies.md | NET-04: Build and test after each approved code change | ✅ COVERED | 001, 002 |
| policies.md | NET-04: Authorized performance target, workload, thresholds and guardrails | ✅ COVERED | 001 |
| policies.md | NET-04: Test health, startup, errors and telemetry; no sensitive logs | ✅ COVERED | 001 |
| policies.md | NET-05: Requested plan, explicit strategy, separate runtime/hosting/refactor | ✅ COVERED | 001 |
| policies.md | NET-05: Ordered dependencies, risks, rollback, criteria and skill review | ✅ COVERED | 001, 002 |
| policies.md | NET-05: Stop for approval; no unauthorized deployment or cloud changes | ✅ COVERED | 001, 002 |

**COVERED: 22/25  ·  VIOLATED: 0/25  ·  NOT COVERED: 3/25**
