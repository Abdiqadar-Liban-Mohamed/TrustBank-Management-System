# TrustBank installer

## Build

1. Install [Inno Setup 6](https://jrsoftware.org/isinfo.php) (includes `ISCC.exe`).
2. From the repo root run:

```powershell
.\package-release.ps1
```

This builds Release, stages `dist\TrustBank` (no `database.config`), downloads `SqlLocalDB.msi` into `redist\` if missing, compiles `TrustBank_Setup.exe`, and writes `website\updates\latest.json`.

## Files

| File | Purpose |
|------|---------|
| `TrustBank.iss` | Inno Setup script |
| `Launch_TrustBank.bat` | Starts LocalDB then the app |
| `redist\SqlLocalDB.msi` | Bundled LocalDB (downloaded by package script) |

## Shortcuts

Desktop and Start Menu shortcuts must target `Launch_TrustBank.bat`, not the raw `.exe`.
