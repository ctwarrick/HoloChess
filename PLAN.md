# HoloChess — Completion Plan (full legal chess)

Goal: take the current MVP to a complete, rules-legal chess implementation on
HoloLens 2. Tasks are ordered by dependency. The **Model** column is a budget
hint for delegating each task to an appropriately-sized agent (Haiku for
mechanical work, Sonnet for templated logic, Opus reserved for the rule-critical
logic where a wrong answer is expensive to debug).

> Status as of 2026-06-04, branch `ImplementCastle`. No code has been changed by
> this plan yet — it is a reference.

## Verified bugs / gaps found during review

These are confirmed by reading the source, not speculation:

1. **Dead check flags.** `IsKingChecked()` reads `_isWhiteKingChecked` /
   `_isBlackKingChecked`, but nothing ever sets them, so it always returns
   `false`. — `Assets/Scripts/Board/GameController.cs:250-274`
2. **No "don't leave your own king in check" filtering.** Pins and
   must-respond-to-check are not enforced anywhere. Biggest gap for legal chess.
3. **Pawn attacks don't feed the check-square lists.** `ReSync` reads pawn
   attack squares from `MoveSquares`, but pawns store attacks in
   `_threatSquares`, so a king can currently move into a pawn's diagonal. —
   `Assets/Scripts/Board/GameController.cs:171-185`
4. **`Location` setter typo.** `value.Y >= 0 && value.Y >= 7` should be `<= 7`. —
   `Assets/Scripts/Pieces/Piece.cs:61`
5. En passant is scaffolded (`IsEnPassant`, `CheckEnPassantSquares`,
   `PurgeEnPassant`) but the capture-target square and passed-pawn removal look
   incomplete.
6. Pawn promotion, checkmate/stalemate, and draw conditions do not exist yet.

## Phases

### Phase 0 — Foundation bug fixes (unblocks everything)
| Task | Model | Why |
|------|-------|-----|
| Fix `Location` setter typo | Haiku | One-char fix, zero judgment |
| Wire `_isWhiteKingChecked` / `_isBlackKingChecked` in `ReSync` | Sonnet | Localized logic, clear intent |
| Fix pawn-attack squares feeding the check-square lists | Opus (inline) | Subtle; everything downstream depends on the check-square model |

### Phase 1 — Finish castling (current branch)
| Task | Model | Why |
|------|-------|-----|
| Verify through-check squares + rook `IsFirstMove` gating | Sonnet | Logic exists; needs careful read-through |
| Manual verify in Unity (king + rook move together) | Human / `/verify` | Needs the editor/headset |

### Phase 2 — Legal-move filtering (the hard core)
| Task | Model | Why |
|------|-------|-----|
| Simulate move → reject if own king would be in check (pins, check responses) | Opus (inline) | Highest-stakes logic; everything downstream depends on it |

### Phase 3 — Checkmate / stalemate
| Task | Model | Why |
|------|-------|-----|
| After `SwitchTurn`, detect "side to move has zero legal moves" → mate vs. stalemate | Sonnet → Opus | Sonnet drafts, Opus reviews edge cases |

### Phase 4 — En passant completion
| Task | Model | Why |
|------|-------|-----|
| Fix capture-target square + remove passed pawn on capture | Sonnet | Self-contained in `Pawn.cs`, pattern already present |

### Phase 5 — Pawn promotion
| Task | Model | Why |
|------|-------|-----|
| Detect pawn reaching back rank → swap to chosen piece (logic) | Sonnet | Templated logic |
| Prefab / selection UI wiring | Human | Needs the Unity editor |

### Phase 6 — Draw conditions
| Task | Model | Why |
|------|-------|-----|
| 50-move counter, threefold repetition, insufficient material | Sonnet | Mechanical bookkeeping once check infra exists |

### Phase 7 — End-state UX
| Task | Model | Why |
|------|-------|-----|
| Surface checkmate/stalemate/draw to debug console + lock board | Haiku | Wiring to an existing console |

## Architecture notes (for whoever picks this up)

- `Piece` (abstract `MonoBehaviour`) is the base. `PieceThatCastles : Piece`
  adds `_isFirstMove` (King, Rook). `Pawn` tracks its own first-move/en-passant
  state separately.
- Sliding pieces use the `Mover` strategy classes: `StraightLineMover` (Rook),
  `DiagonalMover` (Bishop); Queen composes both.
- `GameController` owns the `Piece[8,8]` virtual board, the per-side
  check-square lists, turn state, and castling logic.
- Physical play: pieces are dragged via MRTK; `OnCollisionEnter` resolves the
  landing square and validates it against `_moveSquares` / `_threatSquares`.
- `ReSync()` (called from `SwitchTurn`) rebuilds every piece's action squares
  and the aggregate check-square lists each turn — this is the hook where
  check/mate detection belongs.
