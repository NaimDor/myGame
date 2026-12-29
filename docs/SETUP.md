# One-time setup for TestFlight

Any computer works; a Mac isn't needed.

## 1. Unity licence
1. Create a Unity account and install Unity Hub.
2. In Hub, open Preferences → Licenses → Add, and get a free Personal licence (check that you meet its terms).
3. Find the licence file:
   - Windows: `C:\ProgramData\Unity\Unity_lic.ulf`
   - Mac: `/Library/Application Support/Unity/Unity_lic.ulf`

## 2. App Store Connect
1. In the Apple developer portal, register a bundle ID. It can't be changed after release.
2. In App Store Connect, create a new iOS app with that bundle ID.

## 3. GitHub
In this repository, open Settings → Secrets and variables → Actions.

| Secret | Value |
|---|---|
| `UNITY_LICENSE` | The whole contents of the `.ulf` file |
| `UNITY_EMAIL`, `UNITY_PASSWORD` | Your Unity login |
| `APP_STORE_CONNECT_KEY_ID`, `APP_STORE_CONNECT_ISSUER_ID`, `APP_STORE_CONNECT_KEY_P8` | The same values your other apps use |

| Variable | Value |
|---|---|
| `APPLE_TEAM_ID` | Your Apple team ID |
| `BUNDLE_ID` | The bundle ID from step 2 |

## 4. Build
Actions → TestFlight → Run workflow. GitHub shows this button only once the workflow file is on the default branch.
