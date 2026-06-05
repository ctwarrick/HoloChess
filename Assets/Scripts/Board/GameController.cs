using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class GameController : MonoBehaviour
{
    #region Constants
    public const int BlackBackRow = 7;
    public const int WhiteBackRow = 0;
    public const int KingsideCastle = 5;
    public const int QueensideCastle = 3;
    public const int KingsideRookColumn = 7;
    public const int QueensideRookColumn = 0;
    // The king's destination columns when castling. (KingsideCastle /
    // QueensideCastle above are the rook's destination columns.)
    public const int KingsideKingColumn = 6;
    public const int QueensideKingColumn = 2;
    #endregion

    #region Fields
    // Board Controller has the debug log
    private BoardController _boardController;
    // This holds Piece objects to show where the pieces are on the board
    private Piece[,] _virtualBoard;

    // These two lists hold all the attacked squares for each side so kings can't move into check
    List<BoardCoords> _whiteCheckSquares;
    List<BoardCoords> _blackCheckSquares;

    private Color _activeTurn;
    private bool _isWhiteKingChecked;
    private bool _isBlackKingChecked;
    private Dictionary<String, bool> _capturedPieces;
    private int _capturedWhitePawnCount;
    private int _capturedBlackPawnCount;
    #endregion

    #region Properties
    public int CapturedWhitePawnCount
    {
        get { return _capturedWhitePawnCount; }
        set { _capturedWhitePawnCount = value; }
    }

    public int CapturedBlackPawnCount
    {
        get { return _capturedBlackPawnCount; }
        set { _capturedBlackPawnCount = value; }
    }
    public List<BoardCoords> WhiteCheckSquares
    {
        get { return _whiteCheckSquares; }
        set { _whiteCheckSquares = value; }
    }
    public List<BoardCoords> BlackCheckSquares
    {
        get { return _blackCheckSquares; }
        set { _blackCheckSquares = value; }
    }

    public int QueensideCastleColumn
    {
        get { return QueensideCastle; }
    }

    public int KingsideCastleColumn
    {
        get { return KingsideCastle; }
    }

    public Color ActiveTurn
    {
        get { return _activeTurn; }
    }

    public Dictionary<String, bool> CapturedPieces
    {
        get { return _capturedPieces; }
    }
    #endregion

    #region Methods
    // Start is called before the first frame update
    void Start()
    {
        CreatePrivateFields();

        _activeTurn = Color.White;
        _boardController = gameObject.GetComponent<BoardController>();

        InitializeCapturedPieceCoords();
    }

    private void CreatePrivateFields()
    {
        _virtualBoard = new Piece[8, 8];
        _whiteCheckSquares = new List<BoardCoords>();
        _blackCheckSquares = new List<BoardCoords>();
        _capturedPieces = new Dictionary<string, bool>();
        _capturedBlackPawnCount = 0;
        _capturedWhitePawnCount = 0;
    }

    private void InitializeCapturedPieceCoords()
    {
        string filePath = Path.Combine(Application.streamingAssetsPath, "CapturedCoords.csv");
        var sr = new StreamReader(filePath);

        for (int row = 0; row <= 13; row++)
        {
            string line = sr.ReadLine();
            string[] coordText = line.Split(',');
            _capturedPieces.Add(coordText[0], false);
        }
    }

    // Update is called once per frame
    void Update()
    {

    }


    public void SwitchTurn()
    {
        ReSync();

        // Clear debug console
        _boardController.DebugConsole.Clear();

        // Switch active side
        if (_activeTurn == Color.Black)
        {
            _activeTurn = Color.White;
            _boardController.DebugConsole.Write("White's Turn");
        }
        else
        {
            _activeTurn = Color.Black;
            _boardController.DebugConsole.Write("Black's Turn");
        }

#nullable enable
        foreach (Piece? piece in _virtualBoard)
        {
            if (piece != null)
            {
                piece.ReportMoves();
            }
            
        }
    }
#nullable disable

    public void ReSync()
    {
        _whiteCheckSquares.Clear();
        _blackCheckSquares.Clear();

        var whiteKingSquare = new BoardCoords();
        var blackKingSquare = new BoardCoords();

        // Re-sync piece awareness and rebuild the squares each side controls.
        for (int x = 0; x <= 7; x++)
        {
            for (int y = 0; y <= 7; y++)
            {
                Piece piece = _virtualBoard[x, y];

                if (piece == null)
                {
                    continue;
                }

                piece.UpdateActionSquares();

                // Remember where the kings are so we can flag check below, once
                // both sides' controlled squares have been fully built.
                if (piece is King)
                {
                    if (piece.Color == Color.White)
                    {
                        whiteKingSquare = piece.Location;
                    }
                    else
                    {
                        blackKingSquare = piece.Location;
                    }
                }

                // Add every square this piece controls to its side's list, so the
                // opposing king cannot move into it.
                List<BoardCoords> controlled = piece.Color == Color.White
                    ? _whiteCheckSquares
                    : _blackCheckSquares;

                foreach (BoardCoords square in GetControlledSquares(piece))
                {
                    if (controlled.Contains(square) == false)
                    {
                        controlled.Add(square);
                    }
                }
            }
        }

        // A king is in check when its own square is controlled by the opponent.
        _isWhiteKingChecked =
            whiteKingSquare.X >= 0 && _blackCheckSquares.Contains(whiteKingSquare);
        _isBlackKingChecked =
            blackKingSquare.X >= 0 && _whiteCheckSquares.Contains(blackKingSquare);
    }

    /// <summary>
    /// Returns every square a piece controls for king-safety purposes. All pieces
    /// control the squares they threaten (their ThreatSquares). Non-pawns also
    /// control the empty squares they can move to. A pawn does NOT control the
    /// square directly ahead of it, so a pawn's MoveSquares are deliberately
    /// excluded.
    /// </summary>
    private static List<BoardCoords> GetControlledSquares(Piece piece)
    {
        var squares = new List<BoardCoords>(piece.ThreatSquares.Keys);

        if (piece is Pawn == false)
        {
            squares.AddRange(piece.MoveSquares.Keys);
        }

        return squares;
    }

#nullable enable
    public Piece? ReturnPiece(BoardCoords coords)
    {
        if (coords.X < 0 || coords.Y < 0)
        {
            return null;
        }
        else if (_virtualBoard[coords.X, coords.Y] == null)
        {
            return null;
        }
        else
        {
            return _virtualBoard[coords.X, coords.Y];
        }
    }
#nullable disable

    public bool IsSquareChecked(BoardCoords coords, Color color)
    {
        if (color == Color.Black)
        {
            if (_blackCheckSquares.Contains(coords))
            {
                return true;
            }
            else
            {
                return false;
            }
        }
        else
        {
            if (_whiteCheckSquares.Contains(coords))
            {
                return true;
            }
            else
            {
                return false;
            }
        }
    }
    public bool IsKingChecked(Color color)
    {
        if (color == Color.Black)
        {
            if (_isBlackKingChecked == true)
            {
                return true;
            }
            else
            {
                return false;
            }
        }
        else
        {
            if (_isWhiteKingChecked == true)
            {
                return true;
            }
            else
            {
                return false;
            }
        }
    }

#nullable enable
    public void BoardUpdate(Piece? piece, BoardCoords coords)
    {
        _virtualBoard[coords.X, coords.Y] = piece;
    }

    public void PurgeEnPassant()
    {
        for (int x = 0; x <= 7; x++)
        {
            for (int y = 0; y <= 7; y++)
            {
                if (_virtualBoard[x,y] is Pawn pawn)
                {
                    pawn.IsEnPassant = false;
                }
            }
        }
    }
#nullable disable
    public bool CanCastleQueenside(Color color)
    {
        int y = FindBackRow(color);
        Color opponent = color == Color.White ? Color.Black : Color.White;

        // The b-file square (column 1) only has to be empty so the rook can
        // pass; the king never travels through it, so it need not be free of
        // attack. The king's path is e -> d -> c (columns 4, 3, 2).
        return ReturnPiece(new BoardCoords(0, y)) is Rook rook &&
               rook.IsFirstMove == true &&
               ReturnPiece(new BoardCoords(1, y)) == null &&
               ReturnPiece(new BoardCoords(2, y)) == null &&
               ReturnPiece(new BoardCoords(3, y)) == null &&
               IsSquareChecked(new BoardCoords(2, y), opponent) == false &&
               IsSquareChecked(new BoardCoords(3, y), opponent) == false;
    }

    public bool CanCastleKingside(Color color)
    {
        int y = FindBackRow(color);
        Color opponent = color == Color.White ? Color.Black : Color.White;

        // The king's path is e -> f -> g (columns 4, 5, 6); f and g must be
        // empty and unattacked by the opponent.
        return ReturnPiece(new BoardCoords(7, y)) is Rook rook &&
               rook.IsFirstMove == true &&
               ReturnPiece(new BoardCoords(5, y)) == null &&
               ReturnPiece(new BoardCoords(6, y)) == null &&
               IsSquareChecked(new BoardCoords(5, y), opponent) == false &&
               IsSquareChecked(new BoardCoords(6, y), opponent) == false;
    }

    /// <summary>
    /// Hardcodes the logic for moving the queenside rook to cover the king when
    /// castling queenside
    /// </summary>
    /// <param name="color"></param>
    public void CastleKingside(Color color)
    {
        if (CanCastleKingside(color) == false)
        {
            throw new InvalidOperationException(color.ToString() +
                                                "Cannot legally castle to kingside.");
        }

        BoardCoords oldSquare = new BoardCoords();
        BoardCoords newSquare = new BoardCoords();
        oldSquare.X = KingsideRookColumn;
        newSquare.X = KingsideCastle;

        if (color == Color.Black)
        {
            oldSquare.Y = BlackBackRow;
            newSquare.Y = BlackBackRow;
        }
        else
        {
            oldSquare.Y = WhiteBackRow;
            newSquare.Y = WhiteBackRow;
        }

        Rook castleRook = (Rook)ReturnPiece(oldSquare);

        castleRook.MoveAfterCastle(newSquare);
    }

    public void CastleQueenside(Color color)
    {
        if (CanCastleQueenside(color) == false)
        {
            throw new InvalidOperationException(color.ToString() +
                                                "Cannot legally castle to queenside.");
        }

        BoardCoords oldSquare = new BoardCoords();
        BoardCoords newSquare = new BoardCoords();
        oldSquare.X = QueensideRookColumn;
        newSquare.X = QueensideCastleColumn;

        if (color == Color.Black)
        {
            oldSquare.Y = BlackBackRow;
            newSquare.Y = BlackBackRow;
        }
        else
        {
            oldSquare.Y = WhiteBackRow;
            newSquare.Y = WhiteBackRow;
        }

        Rook castleRook = (Rook)ReturnPiece(oldSquare);

        castleRook.MoveAfterCastle(newSquare);
    }

    private int FindBackRow(Color color)
    {
        var y = new int();

        if (color == Color.Black)
        {
            y = BlackBackRow;
        }
        else
        {
            y = WhiteBackRow;
        }

        return y;
    }
    #endregion
}

