# C5CNet — Commit #1 Checklist *(Archived — Initial Bootstrap Complete)*

> **Status:** Archived historical record of the initial `v0.0` bootstrap commit (`e696a25`). Current workflow lives in root [`AGENTS.md`](../AGENTS.md) and [`README.md`](../README.md); license decision is `ADR-011` (MIT) and SDK SHA lives in [`third_party/starcitizen-sdk/PIN.md`](../third_party/starcitizen-sdk/PIN.md).

---

## 1. Create the Repo on GitHub
- **Name:** `C5CNet`
- **Visibility:** **Private** *(keep private until `ADR-011` license choice is locked and v0.1 disclaimer is reviewed!)*
- **Initialize with README / .gitignore / License:** **Leave ALL unchecked** *(we supply our own clean files below).*

## 2. Final Folder Layout for Commit #1

Copy the contents of `c5cnet-kit/` into your empty local `C5CNet/` folder like this:

```text
C5CNet/
├── .gitignore                                     ← copy c5cnet-kit/.gitignore
├── AGENTS.md                                      ← copy c5cnet-kit/03-dev-specs/AGENTS.md
├── CLAUDE.md                                      ← copy c5cnet-kit/03-dev-specs/CLAUDE.md
├── README.md                                      ← copy c5cnet-kit/README.md
├── .claude/
│   └── skills/
│       └── sc-telemetry-compliance/               ← copy c5cnet-kit/skills/sc-telemetry-compliance/
├── .agent/
│   └── skills/
│       └── sc-telemetry-compliance/               ← mirror (or Windows symlink/junction) for Gemini Antigravity
└── docs/
    ├── 01-research/                               ← copy c5cnet-kit/01-research/
    ├── 02-master-doc/                             ← copy c5cnet-kit/02-master-doc/
    └── 03-dev-specs/                              ← copy ADR-LOG, NON-GOALS-GRAVEYARD, SESSION-LEDGER,
                                                      ROADMAP-MILESTONES, MODULE-SPEC-TEMPLATE, specs/
```

*(Tip on Windows PowerShell: you can keep `.claude/skills/sc-telemetry-compliance/` as the single real copy and create a directory junction for `.agent/skills/sc-telemetry-compliance/` so the two folders never drift out of sync.)*

## 3. Exact Commit #1 Commands

```bash
git init -b main
git status                  # Verify NO Game.log, actionmaps.xml, snapshots/, or passphrase files appear!
git add .
git commit -m "chore: v0.0 planning baseline, master doc v2.0, anti-drift specs & CIG skill"
git remote add origin https://github.com/<YOUR-USERNAME>/C5CNet.git
git push -u origin main
```

## 4. Quick Pre-Push Sanity Check (30 Seconds)
- [ ] Repo is **Private** on GitHub.
- [ ] **Zero** Vite/React template files from AI Studio (`package.json`, `vite.config.ts`, `src/App.tsx`) were copied.
- [ ] **Zero** real passphrases, `actionmaps.xml`, `Game.log`, or private keys appear in `git status`.
- [ ] Later, when coding `MOD-01`, pin the exact `cig-oss/starcitizen-sdk` commit SHA inside `docs/03-dev-specs/SESSION-LEDGER.md` and `sc-telemetry-compliance/SKILL.md`.
