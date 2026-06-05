# AGENTS.md — HoloChess

Guidance for AI coding agents (and humans) working in this repo. `CLAUDE.md` is a
symlink to this file.

## What this is

A chess game for **Microsoft HoloLens 2**, built in **Unity 2021.3.16f1** with
the **Mixed Reality Toolkit (MRTK) 2.8.x**. C# scripts live under
`Assets/Scripts/`. It is a work in progress; the roadmap to full legal chess is
in `PLAN.md`.

## Build / run

- Open in Unity 2021.3.16f1+ with the dependencies listed in `README.md`.
- Target: Universal Windows Platform, ARM64, D3D project, Release.
- Deploy the generated `HoloChess.sln` to a HoloLens 2 (or emulator) via Visual
  Studio 2019.
- **There is no automated test suite and no headless run.** Behavior can only be
  verified in the Unity editor or on-device. Do not claim a gameplay change
  "works" from static reasoning alone — flag that it needs editor/device
  verification.

## Code layout

```
Assets/Scripts/
  Pieces/    Piece (abstract base), Pawn, Knight, Bishop, Rook, Queen, King,
             PieceThatCastles (adds _isFirstMove for King/Rook), Color
  Movers/    Mover (abstract), StraightLineMover, DiagonalMover  (slide strategy)
  Board/     GameController (virtual board + rules + turns), BoardController
             (spatial/spawn/board geometry), DebugConsole
  Types/     BoardCoords, SpaceCoords, SquareBounds, SquareType
```

## How the engine fits together

- `Piece` is a `MonoBehaviour`. Each piece maintains two dictionaries:
  `_moveSquares` (non-capturing moves) and `_threatSquares` (captures / checks),
  keyed by `BoardCoords` → `SquareType`.
- Sliding pieces delegate square generation to a `Mover` strategy. Queen composes
  both straight-line and diagonal movers.
- `GameController` owns the authoritative `Piece[8,8]` virtual board, per-side
  check-square lists, the active turn, and castling logic. `ReSync()` (invoked by
  `SwitchTurn()`) rebuilds every piece's action squares and the aggregate
  check-square lists once per turn — this is the central hook for any new rule.
- Physical play: pieces are dragged with MRTK far/near manipulation;
  `OnCollisionEnter` resolves the landing square and validates it against the
  piece's `_moveSquares` / `_threatSquares`. Illegal moves snap the piece back.

## Conventions to match

- Match the surrounding style: `_camelCase` private fields, `PascalCase`
  properties wrapping them, `#region` blocks, XML `///` doc comments on public
  and non-obvious methods.
- `#nullable enable` / `disable` is toggled locally around blocks that use
  nullable reference types — keep that pattern rather than enabling project-wide.
- Coordinates: `BoardCoords` are integer board squares (0–7); `SpaceCoords` are
  world-space positions. Don't conflate them.
- Board state changes go through `GameController.BoardUpdate(...)`; don't mutate
  the virtual board array directly from pieces.

## Working agreements for agents

- Read `PLAN.md` first — it has the ordered roadmap and a list of **verified
  bugs** (dead check flags, pawn-attack/check-square mismatch, `Location` setter
  typo). Don't re-derive these.
- The rule-critical logic — king-in-check detection and "don't leave your own
  king in check" move filtering — is bug-prone and worth careful, high-effort
  work. Don't cut corners there to save effort.
- This is a Unity project: `.meta` files matter. If you add a new script,
  remember Unity generates its `.meta` on next editor open; don't hand-edit GUIDs.
- Don't commit, push, or change branches unless asked.
