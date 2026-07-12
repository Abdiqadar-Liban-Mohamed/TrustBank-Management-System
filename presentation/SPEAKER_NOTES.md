# TrustBank Defense — Speaker Notes

Use with `TrustBank_Defense.html` (open in Chrome/Edge → press **F11**).

**Timing guide:** ~12–15 minutes talk + demo + Q&A.

---

## Slide 1 — Title
- Introduce yourself and the project name/version.
- One sentence: “A Windows banking desktop app with Admin, Employee, and Client roles, using SQLite so any PC can install it.”

## Slide 2 — Agenda
- Don’t read every item; say you’ll cover problem → design → features → security → deployment → demo.

## Slide 3 — Introduction
- Pain: manual work + SQL Server/LocalDB failures on new machines.
- Promise: role-based app + portable DB + simple installer.

## Slide 4 — Objectives
- Emphasize **usability on any PC** and **security**, not only CRUD screens.

## Slide 5 — Scope
- Be honest about out-of-scope (no real online banking / mobile). Shows maturity.

## Slide 6 — Methodology
- Mention iterative build: core banking → security → packaging → Netlify publish.

## Slide 7 — Architecture
- Layers: UI forms → business/session/permissions → DataAccess → SQLite file.
- Website is distribution, not the core banking runtime.

## Slide 8 — Tech stack
- Justify WinForms (desktop office use) and SQLite (zero server setup).

## Slide 9 — Database
- Point to `%LOCALAPPDATA%\TrustBank\TrustBank.db`.
- Mention migration away from LocalDB as a key engineering decision.

## Slides 10–12 — Roles
- Admin = control & oversight.
- Employee = teller operations.
- Client = self-service.
- Permissions are stored and enforced.

## Slide 13 — Security
- PBKDF2, lockout, session timeout, audit — say these protect against common attacks/mistakes.

## Slide 14 — Phase 2
- Ledger + $5,000 approvals + backup = “production-minded” features.

## Slide 15 — Deployment
- Live URL: https://trusstbank.netlify.app/
- Three steps: download → install → login.

## Slide 16 — Demo
- Use demo accounts. Keep demo short and rehearsed.
- Suggested path: Admin dashboard → one transaction → approvals/audit → show website.

## Slide 17 — Challenges
- Lead with LocalDB failure → SQLite solution (strong defense story).

## Slide 18 — Future work
- Pick 2–3 realistic items; don’t overpromise.

## Slide 19 — Conclusion
- Restate value: complete + secure + easy to install.

## Slide 20 — Q&A
- Stay calm; if unknown, say how you’d investigate (logs, DB file, permissions).

---

## Likely questions (prepare answers)

1. **Why SQLite instead of SQL Server?**  
   Portability and zero install friction for end users; sufficient for single-PC / small-office use.

2. **Is data shared across PCs?**  
   Current release is local file DB per machine. Cloud multi-user is future work.

3. **How are passwords stored?**  
   PBKDF2-SHA256 with salt; not plaintext.

4. **How do permissions work?**  
   Flags in `UserPermissions`; UI and actions check them.

5. **What happens on first launch?**  
   Schema created, demo users seeded (when enabled).

6. **How do updates work?**  
   App checks Netlify `latest.json` and can download new Setup.

---

## Demo accounts
- Admin: `admin` / `admin123`
- Employee: `employee` / `employee123`
- Client: `client` / `client123`
