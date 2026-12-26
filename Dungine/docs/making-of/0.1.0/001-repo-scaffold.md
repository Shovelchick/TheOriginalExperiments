# 001: The repository scaffold

- **Date:** 2026-11-30
- **Status:** Done
- **Area:** tooling, docs

## The goal

The Knight is a simple card game for Windows and macOS. Before writing any game code we wanted a home for it: a clear folder structure, a licence, and a set of instructions so that both people and AI helpers work the same way.

## What we did

The repository starts with a deliberately small set of top-level pieces:

| Path | What it is for |
| --- | --- |
| `README.md` | The front page: title, badges and links to the docs. It is still a placeholder. |
| `LICENSE` | Apache 2.0. |
| `AGENT.md` | The master instruction file for AI coding helpers working on this repo. |
| `agents/` | Specialist instruction files the master routes to: C# coding, tests, XML docs, MonoGame (core, graphics, content, input/audio, gameplay, testing) and worldbuilding. |
| `docs/` | Everything written about the game: changelog, roadmap, FAQ, known issues, troubleshooting, notices, plus `man/` (manual), `rn/` (release notes) and `lore/` (the world and story). |
| `src/` | All source code (see the next chapter). |

Most of the `docs/` files are stubs for now. They exist so the structure is settled early and we only have to fill them in as the game grows.

## Decisions and trade-offs

- **Code and docs are separate trees.** `src/` holds only things that build; `docs/` holds only things people read. This keeps build tooling away from prose.
- **Specialist agent files instead of one huge instruction file.** The master `AGENT.md` picks which specialist applies to a task, so helpers load only what they need.
- **A "making of" journal from day one.** The `docs/making-of/` folder you are reading was added right after the scaffold, so the story starts at the beginning.

## Pictures and attachments

None for this chapter. A diagram of the folder structure could be added to [`assets/001-repo-scaffold/`](assets/001-repo-scaffold/) later.

## Verification

Folder contents were inspected directly. Nothing in this chapter is executable.

## What's next

Create the actual game project: [chapter 002](002-monogame-project-setup.md).
