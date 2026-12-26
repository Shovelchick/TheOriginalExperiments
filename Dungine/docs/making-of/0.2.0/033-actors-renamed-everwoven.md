# 033 — "Actors" renamed "Everwoven"

The owner renamed the main characters of Vielloom from "Actors" to "Everwoven".

- The data folder `src/AppData/Actor/` is now `src/AppData/Everwoven/` (moved with `git mv`, so history follows). Character files and images keep their names.
- `Game/Pak.json`, `Match.json` and the tests point at `Everwoven/...`.
- Comments in `Settings.cs` and `SimpleOpponent.cs`, `src/AppData/README.md` and `docs/lore/Mob-Colors.md` say "Everwoven".
- Earlier making-of chapters are left as written; they describe the game as it was then.
- No type or class was called Actor, so no code names changed. Nothing the player sees showed the word.

## Agent files

The owner moved the series conventions to `agents/Dungine-Series-Conventions.md` and asked for all agent files to be put in good shape. Fixed: a doubled `.agent.agent.md` link and old `Agent-MonoGame-*.md` / `AGENT-Dotnet-*.md` names in `AGENT.md` and `Repository-Readme.agent.md`; `AGENTS.md` links (the file is `AGENT.md`) in the MonoGame and worldbuilding agents; the conventions file's `../../` links; `Actor/` to `Everwoven/`; the startup section (studio logo flow, kept intros); a keywords and Collection note; and a worldbuilding pointer to a "creative-writing guidance" section that did not exist. `AGENT.md` now lists the conventions file in its routing table. Every relative link in `AGENT.md` and `agents/` was checked to exist.
