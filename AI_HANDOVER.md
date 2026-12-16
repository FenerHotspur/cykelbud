# AI_HANDOVER — Cykelbud

> Project: **Cykelbud** · Repository: https://github.com/FenerHotspur/cykelbud · Default branch: `main` · Docs written 2026-12-17 during the GitHub migration.

This file is written for any AI assistant (ChatGPT, Gemini, Claude, …) or human developer taking over. It is self-contained: you do not need previous chat history.

## 1. What the project does
1–4 player couch game: Copenhagen bike couriers race to deliver. 16-bit HD pixel look. Unity, aimed at Xbox/PC.

## 2. Technology and architecture (short; details in ARCHITECTURE.md)
Unity 6000.6.9f1, C# (Bike.cs, City.cs, CityMap.cs, Controls.cs, CykelbudGame.cs, Lang.cs, PixelArt.cs), Editor ModelImportSetup.cs.

Repository layout:
- unity/Cykelbud/ — Unity project
- OYUN-TASARIMI.md — design; YOL-HARITASI.md — roadmap; KARARLAR.md — decisions (pending/taken)
- screenshots/

## 3. Current status
**Works (as recorded by the project files; re-verify before relying on it):**
- Early prototype scripts

**Does not work / known problems:**
- Early stage; not playable end-to-end (not verified)

## 4. Install, build, run
1. Open unity/Cykelbud in Unity 6000.6.9f1.

## 5. Test
- None yet.

CI: No CI (engine needs a licensed desktop install); see TESTING.md.

## 6. Next tasks (in order)
1. Owner decisions pending in KARARLAR.md: final name, shared screen vs split screen, first district (Valby proposed)

## 7. Important decisions already taken
- 03.12.2026: idea Cykelbud, engine Unity + Xbox PC packages, 16-bit pixel HD

## 8. Do not change without understanding the dependencies
- —

## 9. What is NOT in this repository (and why)
- Library/, Temp/, Logs/, zip archives

## 10. History
One snapshot commit.

## 11. Rules for whoever continues
- The owner (GitHub: FenerHotspur) makes product decisions; ask before purchases, publishing, deleting, or changing visibility.
- Work on a branch, open a pull request, describe what you tested. Never force-push the default branch.
- Never commit secrets: keystores, passwords, API keys, Plex tokens, `.env` files, `local.properties`.
- Keep this file, PROJECT_STATUS.md and CHANGELOG.md updated in the same pull request as the change.
- A successful command is not proof: re-read/re-run to verify, and write down what was not tested.
