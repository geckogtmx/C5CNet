# C5CNet — Living Bug Ledger (`BUG-LEDGER.md`)

> **Authority Level:** Single Owner for Live Playtest & QA Defects  
> **Rule:** Every bug found during live Star Citizen testing or code review gets a sequential `BUG-XXX` ID, severity, root cause, and linked fix task ID. Never delete resolved bugs—mark them `FIXED` with the task ID and verification date.

---

## Active & Resolved Bugs

| Bug ID | Severity | Status | Source | Summary & Root Cause | Fix Task |
| :--- | :---: | :---: | :--- | :--- | :--- |
| `BUG-001` | **High** | `FIXED (2027-01-01)` | `T-02.13` (`1.1`) | **Settings drawer stays open permanently + wrong label:** `#desktop-drawer` had class `desktop-only`, and `renderTopBar()` stripped `.hidden` from every `.desktop-only` element at 20 Hz, immediately re-opening the drawer after close/auto-collapse. Button label should be **`Settings`** only (not `Settings & LAN`). | `T-02.12d` |
| `BUG-002` | **High** | `FIXED (2027-01-01)` | `T-02.13` (`4.2`) | **Cannot type directly into text inputs (`WS_EX_NOACTIVATE`):** `MainForm` blocked window activation unconditionally (`ADR-003`), preventing keyboard input in `<input>`/`<textarea>` and forcing clipboard `Paste Name` workarounds while Star Citizen's cursor lock still prevented reaching Monitor 2 in flight. Resolved by superseding `ADR-003` with **`ADR-020`** (standard Windows activation on Monitor 2; zero-Alt-Tab control via LAN/Stream Deck/HOTAS/Voice; cross-monitor focus trick parked as research task `R-01`). | `T-02.12d` |
| `BUG-003` | **High** | `FIXED (2027-01-01)` | `T-02.13` (`2.xx`, `4.xx`) | **Tab / Role / Preset mismatch (`Systems` tab & non-game preset names):** 4 tabs (`FLIGHT`, `SYSTEMS`, `TURRET`, `ON FOOT`) conflicted with 8 factory presets (`Combat / Security / Escort`, `Hauling`, `Minimal`, etc.). Unify strictly 1:1 into **5 Tabs = 5 Roles = 5 Factory Presets**: **`On Foot`**, **`Flight`**, **`Turret`**, **`Mining`**, **`Salvage`**. | `T-02.12d` |
| `BUG-004` | **High** | `FIXED (2027-01-01)` | `T-02.13` (`2.2`, `2.4`) | **Wrong seat/role detection in live Star Citizen Alpha 5.0:** (1) Normal SCM pilot flight reports `ActorOperatorMode.Combat`, flipping Pilot seats to `Combat/Systems`; (2) Captain/MFD seats report `ActorCrewRole.Crew`, misclassifying them as `Turret`; (3) `Turret` check ran before `Mining`/`Salvage`, misclassifying MOLE/Reclaimer operator seats as `Turret`. | `T-02.12d` |

---

## Parked Research Items (Not Bugs — Future Investigation)

| ID | Topic | Rationale |
| :--- | :--- | :--- |
| `R-01` | **EAC-Safe Cross-Monitor Input Without Losing Game Focus** | Investigate whether an EAC-safe technique (e.g., Interaction Mode `F` interaction, modifier-key release, or Windows input routing) can ever allow Monitor 2 mouse clicks without stealing Star Citizen focus. Strictly research-only until proven; do **not** re-add `WS_EX_NOACTIVATE` (`ADR-020`, `DRP-FOC-01`). |
