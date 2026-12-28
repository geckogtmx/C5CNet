# C5CNet — Claude Code CLI Entry (`CLAUDE.md`)

Read and obey **`AGENTS.md`** in full before taking any action. It is the canonical shared rule set for both **Claude Code CLI** and **Gemini Antigravity**.

## Claude Code CLI Specific Pointers
- **Canonical Skill Path:** `.claude/skills/sc-telemetry-compliance/SKILL.md` *(invoke whenever touching telemetry, `TriggerGameAction`, gRPC/passphrase auth, `Game.log`, `actionmaps.xml`, overlays, or org/social sharing)*.
- **Role Split (from Master Blueprint):**
  - **Claude Code CLI:** Primary builder for strict C# `.NET 8` (`TreatWarningsAsErrors`), Win32 interop (`WS_EX_NOACTIVATE`, `Vortice.DirectInput`), gRPC client, `dIKta.me` voice integration, and Three.js spatial UI.
  - **Gemini Antigravity:** Ideal partner for massive context sweeps (raw telemetry JSON dumps, full `actionmaps.xml`, `.proto` diffs, log analysis, and independent compliance audits) — and seamless fallback builder via `SESSION-LEDGER.md`.
- **Single-Operator Reminder:** All code is written by AI agents. Keep diffs focused, verify against `sc-telemetry-mock` / unit tests locally, never break working milestones, and end each session with updated `docs/03-dev-specs/SESSION-LEDGER.md` plus a concise plain-English smoke test.

## Non-Negotiable 5-Line CIG Reminder
1. **§5:** Zero automated live telemetry pooling across players.
2. **§4:** Every `TriggerGameAction` requires an explicit single player input.
3. **License:** 100% free & non-commercial + unofficial branding notice.
4. **EAC:** Zero memory read, DLL injection, hooking, or game-file writes.
5. **Truth Order:** CIG Skill → `ADR-LOG.md` → Master Doc v2.0 → `MOD-XX` Spec → `SESSION-LEDGER.md` → Chat memory.
