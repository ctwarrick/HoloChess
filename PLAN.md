# HoloChess — Completion Plan (full legal chess)

Goal: take the current MVP to a complete, rules-legal chess implementation on
HoloLens 2. Tasks are ordered by dependency. The **Model** column is a budget
hint for delegating each task to an appropriately-sized agent (Haiku for
mechanical work, Sonnet for templated logic, Opus reserved for the rule-critical
logic where a wrong answer is expensive to debug).

> Status as of 2026-06-04, branch `ImplementCastle`. Phase 0 complete and Phase 1
> (castling) implemented; both await a Unity-editor compile + playtest. See the
> per-phase status notes below.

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
7. **Broken equality contract in `BoardCoords`.** `GetHashCode()` returns the
   reference-based `base.GetHashCode()` while `==` / `Equals` are value-based, so
   `Dictionary<BoardCoords,…>` lookups (e.g. `_moveSquares[landingSquare]` at
   `King.cs:201`) key by reference, not value. `List<BoardCoords>.Contains` is
   unaffected. One-line fix (`return _x * 8 + _y;`) but it changes
   currently-"working" dictionary behavior, so playtest on its own. —
   `Assets/Scripts/Types/BoardCoords.cs:135`
8. **Pawns don't control empty diagonals.** `Pawn.CheckThreatSquares` only
   records a threat square when the diagonal is occupied by an enemy, so empty
   pawn-guarded squares are in no control list and a king can move onto one —
   into check, uncaught. Distinct from the Phase 2 ordering fix: the pawn must
   record both diagonals as controlled regardless of occupancy, without leaking
   into pawn capture-move validation (which keys off occupied threat squares). —
   `Assets/Scripts/Pieces/Pawn.cs:126`

## Phases

### Phase 0 — Foundation bug fixes (unblocks everything)
| Task | Model | Why |
|------|-------|-----|
| Fix `Location` setter typo | Haiku | One-char fix, zero judgment |
| Wire `_isWhiteKingChecked` / `_isBlackKingChecked` in `ReSync` | Sonnet | Localized logic, clear intent |
| Fix pawn-attack squares feeding the check-square lists | Opus (inline) | Subtle; everything downstream depends on the check-square model |

> **Phase 0 status (2026-06-04): done (code), pending Unity playtest.** Bug 4
> fixed (`Piece.cs:61`); bugs 1 & 3 fixed together by reworking
> `GameController.ReSync` so every piece feeds its `ThreatSquares` into the
> per-side controlled-square lists and the check booleans are set once the lists
> are complete. Carryover for Phase 2: the castling gate reads `IsKingChecked`
> mid-`ReSync`, so it sees last-ply check state. Bug 7 left unfixed pending its
> own playtest.

### Phase 1 — Finish castling (current branch)
| Task | Model | Why |
|------|-------|-----|
| Verify through-check squares + rook `IsFirstMove` gating | Sonnet | Logic exists; needs careful read-through |
| Manual verify in Unity (king + rook move together) | Human / `/verify` | Needs the editor/headset |

> **Phase 1 status (2026-06-04): implemented, pending Unity playtest.** The
> read-through found castling could not work — six interlocking bugs, now fixed:
> (A) `King.HandleBoardCollision` compared the king's landing column against the
> rook's destination columns (3/5) instead of the king's (2/6), so the trigger
> never fired; (B) `CanCastle*` passed the king's own color to `IsSquareChecked`,
> testing whether *friendly* pieces controlled the path (king controls d1/f1 →
> castle denied) — now passes the opponent's color; (C) the castle helpers
> re-validated after the king occupied the destination square → now the rook
> moves first, while the board still shows the pre-move position; (D)
> `CanCastleQueenside` over-checked the b-file (col 1) for attack — removed; (E)
> `Rook.MoveAfterCastle` never called `BoardUpdate` → virtual board desync, now
> fixed (also clears the rook's `_isFirstMove`); (F) `CanCastle*` could NRE on a
> null rook square — now a safe `is Rook` pattern. Added `KingsideKingColumn` /
> `QueensideKingColumn` constants. Known benign carryover: the king's
> `_isFirstMove` is cleared one `ReSync` late (pre-existing, not exploitable in
> turn order).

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
