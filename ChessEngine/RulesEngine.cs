using Chess.Core;
using static Chess.Core.BoardUtils;

/// <summary>
/// Core rules validation system for chess.
/// 
/// The RulesEngine is responsible for:
/// - Validating player moves
/// - Detecting check, checkmate, and stalemate
/// - Generating legal moves
/// - Detecting attacks on tiles
/// 
/// The engine separates:
/// 1. Movement pattern validation (piece rules)
/// 2. Pseudo-legal move generation
/// 3. Full legality validation (king safety)
/// 
/// NOTE:
/// THis class does NOT store board state. It operates on
/// <see cref="BoardState"> instances provides by the Game Master
/// </summary>
public class RulesEngine
{
    /// <summary>
    /// Prcomputed tile offsets representing all possilbe knight jumps
    /// relative to a tile index in the 0-63 board representation.
    /// </summary>
    private static readonly int[] knightOffsets = { -17, -15, -10, -6, 6, 10, 15, 17 };

    /// <summary>
    /// Precomputed tile offset representing all adjacent king moves.
    /// </summary>
    private static readonly int[] kingOffsets = { -9, -8, -7, -1, 1, 7, 8, 9 };

    /// <summary>
    /// Initiazlizes the rules engine with no active rule mods
    /// </summary>
    public RulesEngine()
    {

    }

    /// <summary>
    /// Validates a proposed move against chess rules.
    /// 
    /// Validation occurs in two phases:
    /// 
    /// 1. Movement pattern Validation
    ///    Ensures the piece moves according to its rules
    ///    
    /// 2. King Safety Validation
    ///    The move is simulated on a clone board and
    ///    rejected if it leaves the player's king in check.
    ///    
    /// Special flags such as <see cref="Move.IsCastle"> and
    /// <see cref="Move.IsEnpassant"/> may be set during validation.
    /// </summary>
    /// <param name="board">Current board state.</param>
    /// <param name="move">Proposed move (may be modified)</param>
    /// <returns>
    /// Legal if valid,
    /// Promotion if pawn promotion is required,
    /// Illegal otherwise.
    /// </returns>
    public MoveResult ValidateMove(BoardState board, ref Move move)
    {
        MoveResult psuedo = ValidateMovementPattern(board, ref move);

        // If not legal in psudo terms, its completely illegal
        if (psuedo == MoveResult.Illegal)
        {
            return MoveResult.Illegal;
        }

        BoardState cloneBoard = board.Clone();
        cloneBoard.ApplyMove(move);

        if (IsInCheck(cloneBoard, board.SideToMove))
        {
            return MoveResult.Illegal;
        }

        // Psuedo legal move has been checked to be legal
        return psuedo;
    }

    /// <summary>
    /// Determines if the specified player's king is currently under attack
    /// </summary>
    public bool IsInCheck(BoardState board, PieceColor color)
    {
        int kingTile = FindKingTile(board, color);
        return IsTileAttacked(board, kingTile, color);
    }

    /// <summary>
    /// Determines if the specified player is in checkmate.
    /// A player is in checkmate if:
    /// - Their king is in check
    /// - They have no legal moves.
    /// </summary>
    public bool IsCheckMate(BoardState board, PieceColor color)
    {
        return IsInCheck(board, color) && !HasAnyLegalMoves(board, color);
    }

    /// <summary>
    /// Determines if the game is in stalemate for the specified player.
    /// Stalemate occurs when:
    /// - The king is NOT in check
    /// - The player has no legal moves.
    /// </summary>
    public bool IsStaleMate(BoardState board, PieceColor color)
    {
        return !IsInCheck(board, color) && !HasAnyLegalMoves(board, color);
    }

    /// <summary>
    /// Generates all fully legal moves available to a player.
    /// 
    /// This method:
    /// 1. Generates pseudo-legal moves for every piece
    /// 2. Simulates each move on a clones board
    /// 3. Removes moves that leave the king in check
    /// </summary>
    /// <returns>A list of all legal moves avaibale to the player</returns>
    public List<Move> GenerateLegalMoves(BoardState board, PieceColor color)
    {
        List<Move> legalMoves = new List<Move>();

        for (int tile = 0; tile < 64; tile++)
        {
            if (board[tile].IsEmpty || board[tile].Color != color)
            {
                continue;
            }

            List<Move> candidates = GenerateCandidateMoves(board, tile);

            // Apply the moves and check if they leave king in danger. If they don't, add them to legalMoves.
            foreach (Move move in candidates)
            {
                BoardState clone = board.Clone();
                clone.ApplyMove(move);

                if (!IsInCheck(clone, color))
                {
                    legalMoves.Add(move);
                }
            }
        }

        return legalMoves;
    }

    /// <summary>
    /// Returns all legal destination tiles for a specific piece.
    /// 
    /// This is typically used by the UI to highlight valid
    /// move targets when a player selects a piece.
    /// <returns>A list of all tile positions that are legal destinations</returns>
    public List<int> GetLegalDestinationTiles(BoardState board, int fromTile)
    {
        List<int> tiles = new List<int>();

        if (board[fromTile].IsEmpty)
        {
            return tiles;
        }

        var candidates = GenerateCandidateMoves(board, fromTile);

        // Check and see if move leaves king in danger. If not, add the destination tile to tiles.
        foreach (Move move in candidates)
        {
            BoardState clone = board.Clone();
            clone.ApplyMove(move);

            if (!IsInCheck(clone, board.SideToMove))
            {
                tiles.Add(move.ToTile);
            }
        }

        return tiles;
    }

    /// <summary>
    /// Returns true if the specified player has at least has at least one fully legal move available.
    /// Exists early as soon as one legal move is found to avoid unecessary computation.
    /// Used internally by <see cref="IsCheckMate"/> and <see cref="IsStaleMate">
    /// </summary>
    /// <param name="board"></param>
    /// <param name="color"></param>
    /// <returns></returns>
    private bool HasAnyLegalMoves(BoardState board, PieceColor color)
    {
        for (int tile = 0; tile < 64; tile++)
        {
            if (board[tile].IsEmpty || board[tile].Color != color)
            {
                continue;
            }

            List<Move> candidates = GenerateCandidateMoves(board, tile);
            foreach (Move move in candidates)
            {
                BoardState clone = board.Clone();
                clone.ApplyMove(move);

                if (!IsInCheck(clone, color))
                {
                    return true; // Early exit. Saves resources
                }
            }
        }
        return false;
    }

    /// <summary>
    /// Generates pseudo-legal candidate moves for a piece.
    /// 
    /// Pseudo moves obey movement rules but do NOT gurantee king safety.
    /// 
    /// These moves must still be validatd against check conditions 
    /// before being considered fully legal.
    /// </summary>
    private List<Move> GenerateCandidateMoves(BoardState board, int fromTile)
    {
        Piece piece = board[fromTile];

        List<Move> pseudoMoves = new List<Move>();

        switch (piece.Type)
        {
            case PieceType.King:
                pseudoMoves.AddRange(GeneratePseudoKingMoves(board, fromTile));
                break;
            case PieceType.Queen:
                pseudoMoves.AddRange(GeneratePseudoQueenMoves(board, fromTile));
                break;
            case PieceType.Rook:
                pseudoMoves.AddRange(GeneratePseudoRookMoves(board, fromTile));
                break;
            case PieceType.Bishop:
                pseudoMoves.AddRange(GeneratePseudoBishopMoves(board, fromTile));
                break;
            case PieceType.Knight:
                pseudoMoves.AddRange(GeneratePseudoKnightMoves(board, fromTile));
                break;
            case PieceType.Pawn:
                pseudoMoves.AddRange(GeneratePseudoPawnMoves(board, fromTile));
                break;
            case PieceType.None:
                return pseudoMoves;
        }

        return pseudoMoves;
    }

    #region Movement Pattern Validation

    /// <summary>
    /// Dispatches movement pattern validation to the appropriate piece-specfic method.
    /// Checks rule mods first; falls back to default chess rules if no mod overrides the piece.
    /// </summary>
    private MoveResult ValidateMovementPattern(BoardState board, ref Move move)
    {
        Piece movingPiece = board[move.FromTile];

        switch (movingPiece.Type)
        {
            case PieceType.King:
                return ValidateMovementPatternKing(board, ref move);
            case PieceType.Queen:
                return ValidateMovementPatternQueen(board, move);
            case PieceType.Rook:
                return ValidateMovementPatternRook(board, move);
            case PieceType.Bishop:
                return ValidateMovementPatternBishop(board, move);
            case PieceType.Knight:
                return ValidateMovementPatternKnight(board, move);
            case PieceType.Pawn:
                return ValidateMovementPatternPawn(board, ref move);
            default:
                return MoveResult.Illegal;
        }
    }

    /// <summary>
    /// Validates king movement, including normal one-square moves and castling.
    /// Sets <see cref="Move.IsCastle"/> if the move is valid castling attempt
    /// </summary>
    private MoveResult ValidateMovementPatternKing(BoardState board, ref Move move)
    {
        int fromRow = GetRow(move.FromTile);
        int fromCol = GetCol(move.FromTile);

        int toRow = GetRow(move.ToTile);
        int toCol = GetCol(move.ToTile);

        int rowDiff = toRow - fromRow;
        int colDiff = toCol - fromCol;

        // Normal 1 tile movement
        if ((Math.Abs(rowDiff) == 1 || rowDiff == 0) && (Math.Abs(colDiff) == 1 || colDiff == 0) && IsTileFreeOrEnemy(board, move.ToTile, board[move.FromTile].Color))
        {
            return MoveResult.Legal;
        }

        // Castling
        PieceColor movingColor = board[move.FromTile].Color;
        CastlingRights castling = board.Castling;
        int kingStartingTile = (movingColor == PieceColor.White) ? 4 : 60;
        bool canCastleKingSide = (movingColor == PieceColor.White) ? castling.WhiteKingSide : castling.BlackKingSide;
        bool canCastleQueenSide = (movingColor == PieceColor.White) ? castling.WhiteQueenSide : castling.BlackQueenSide;
        bool isUnderAttack = IsInCheck(board, movingColor);

        if ((Math.Abs(colDiff) == 2) && rowDiff == 0 && move.FromTile == kingStartingTile && !isUnderAttack) // Checks if move is an attempted caslte move
        {
            // Checking if space is open to perform castling
            bool kingSideOpen = (board[kingStartingTile + 1].IsEmpty && board[kingStartingTile + 2].IsEmpty);
            bool queenSideOpen = (board[kingStartingTile - 1].IsEmpty && board[kingStartingTile - 2].IsEmpty && board[kingStartingTile - 3].IsEmpty);
            bool kingSideNotAttacked = !(IsTileAttacked(board, kingStartingTile + 1, board.SideToMove) || IsTileAttacked(board, kingStartingTile + 2, board.SideToMove));
            bool queenSideNotAttacked = !(IsTileAttacked(board, kingStartingTile - 1, board.SideToMove) || IsTileAttacked(board, kingStartingTile - 2, board.SideToMove));

            if (colDiff > 0 && canCastleKingSide && kingSideOpen && kingSideNotAttacked) // Attempted king side caslting
            {
                move.IsCastle = true;
                return MoveResult.Legal;
            }

            if (colDiff < 0 && canCastleQueenSide && queenSideOpen && queenSideNotAttacked) // Attempted queen side castle
            {
                move.IsCastle = true;
                return MoveResult.Legal;
            }
        }

        return MoveResult.Illegal;
    }

    /// <summary>
    /// Validates queen movement by delegating to rook and bishop validators.
    /// A queen move is legal if it is legal for either a rook or a bishop.
    /// </summary>
    private MoveResult ValidateMovementPatternQueen(BoardState board, Move move)
    {
        MoveResult rookResult = ValidateMovementPatternRook(board, move);
        MoveResult bishopResult = ValidateMovementPatternBishop(board, move);

        if (rookResult == MoveResult.Legal || bishopResult == MoveResult.Legal)
        {
            return MoveResult.Legal;
        }

        return MoveResult.Illegal;
    }

    /// <summary>
    /// Validates rook movement along ranks and files.
    /// Ensures the path between source and destination is clear.
    /// </summary>
    private MoveResult ValidateMovementPatternRook(BoardState board, Move move)
    {
        int fromRow = GetRow(move.FromTile);
        int fromCol = GetCol(move.FromTile);

        int toRow = GetRow(move.ToTile);
        int toCol = GetCol(move.ToTile);

        // Horizontal movement
        if (fromRow == toRow)
        {
            int step = (toCol > fromCol) ? 1 : -1;
            return IsSlidingPathClear(board, move, step) ? MoveResult.Legal : MoveResult.Illegal;
        }

        // Vertical movement
        if (fromCol == toCol)
        {
            int step = (toRow > fromRow) ? 8 : -8;
            return IsSlidingPathClear(board, move, step) ? MoveResult.Legal : MoveResult.Illegal;
        }

        return MoveResult.Illegal;
    }

    /// <summary>
    /// Validates bishop movement along diagonals.
    /// Ensures row and column deltas are equal and the path is clear.
    /// </summary>
    private MoveResult ValidateMovementPatternBishop(BoardState board, Move move)
    {
        int fromRow = GetRow(move.FromTile);
        int fromCol = GetCol(move.FromTile);

        int toRow = GetRow(move.ToTile);
        int toCol = GetCol(move.ToTile);

        int rowDiff = toRow - fromRow;
        int colDiff = toCol - fromCol;

        // Must move diagonally
        if (Math.Abs(rowDiff) != Math.Abs(colDiff))
        {
            return MoveResult.Illegal;
        }

        int rowStep = (toRow > fromRow) ? 1 : -1;
        int colStep = (toCol > fromCol) ? 1 : -1;
        int step = rowStep * 8 + colStep;

        return IsSlidingPathClear(board, move, step) ? MoveResult.Legal : MoveResult.Illegal;
    }

    /// <summary>
    /// Validates knight movement in an L-shape
    /// Knights can jump over pieces; only the destination tile is checked.
    /// </summary>
    private MoveResult ValidateMovementPatternKnight(BoardState board, Move move)
    {
        int fromRow = GetRow(move.FromTile);
        int fromCol = GetCol(move.FromTile);

        int toRow = GetRow(move.ToTile);
        int toCol = GetCol(move.ToTile);

        // Horizontal check
        // Basically, check if it moves horizontally 2 tiles, verticall one tile, and see if the destination doesn't have a friendly piece
        if ((toCol == fromCol + 2 || toCol == fromCol - 2) && (toRow == fromRow + 1 || toRow == fromRow - 1) && (IsTileFreeOrEnemy(board, move.ToTile, board[move.FromTile].Color)))
        {
            return MoveResult.Legal;
        }

        // Vertical
        if ((toRow == fromRow + 2 || toRow == fromRow - 2) && (toCol == fromCol + 1 || toCol == fromCol - 1) && (IsTileFreeOrEnemy(board, move.ToTile, board[move.FromTile].Color)))
        {
            return MoveResult.Legal;
        }

        return MoveResult.Illegal;
    }

    /// <summary>
    /// Validates pawn movement, including single advance, double advance,
    /// diagonal capture, en passant, and promotion detection.
    /// Sets <see cref="Move.IsEnpassant"/> if the move is a valid en passant capture.
    /// Returns <see cref="MoveResult.Promotion"/> if the pawn reaches the back rank
    private MoveResult ValidateMovementPatternPawn(BoardState board, ref Move move)
    {
        int fromRow = GetRow(move.FromTile);
        int fromCol = GetCol(move.FromTile);

        int toRow = GetRow(move.ToTile);
        int toCol = GetCol(move.ToTile);

        // White moves "up", Black moves "down"
        int direction = (board[move.FromTile].Color == PieceColor.White) ? 1 : -1;
        int startingRow = (board[move.FromTile].Color == PieceColor.White) ? 1 : 6;
        int promotionRow = (board[move.FromTile].Color == PieceColor.White) ? 7 : 0;

        // Single forward
        if (toCol == fromCol && toRow == fromRow + direction && board[move.ToTile].IsEmpty)
        {
            if (toRow == promotionRow)
            {
                return MoveResult.Promotion;
            }
            else
            {
                return MoveResult.Legal;
            }
        }

        // Double forward 
        int inBetweenTile = move.FromTile + 8 * direction;
        if (fromRow == startingRow && toCol == fromCol && toRow == fromRow + 2 * direction && board[inBetweenTile].IsEmpty && board[move.ToTile].IsEmpty)
        {
            return MoveResult.Legal;
        }

        // Diagonal Capture
        if ((toCol == fromCol + 1 || toCol == fromCol - 1) && toRow == fromRow + direction && !board[move.ToTile].IsEmpty && board[move.ToTile].Color != board[move.FromTile].Color)
        {
            if (toRow == promotionRow)
            {
                return MoveResult.Promotion;
            }
            else
            {
                return MoveResult.Legal;
            }
        }

        // En passant
        if ((toCol == fromCol + 1 || toCol == fromCol - 1) &&
            toRow == fromRow + direction &&
            board[move.ToTile].IsEmpty &&
            board.EnPassantTile == move.ToTile)
        {
            move.IsEnpassant = true;
            return MoveResult.Legal;
        }

        return MoveResult.Illegal;
    }

    #endregion

    #region Pseudo Move Generation

    /// <summary>
    /// Generates all pseudo-legal moves for a king, including nromal moves and castling attempts
    /// </summary>
    /// <param name="board"></param>
    /// <param name="fromTile"></param>
    /// <returns></returns>
    private List<Move> GeneratePseudoKingMoves(BoardState board, int fromTile)
    {
        //Debug.Log("Generating Pseudo King Moves");
        List<Move> moves = new List<Move>();

        // Normal 1 tile movement
        foreach (int offset in kingOffsets)
        {
            int toTile = fromTile + offset;
            if (!IsOnBoard(toTile))
            {
                continue;
            }
            Move proposedMove = new Move(fromTile, toTile);
            if (board[toTile].IsEmpty)
            {
                moves.Add(proposedMove);
            }
            else
            {
                if (board[toTile].Color != board[fromTile].Color)
                {
                    moves.Add(proposedMove);
                }
            }
        }

        // Castling Movements
        bool canCastleKingSide = (board[fromTile].Color == PieceColor.White) ? board.Castling.WhiteKingSide : board.Castling.BlackKingSide;
        bool canCastleQueenSide = (board[fromTile].Color == PieceColor.White) ? board.Castling.WhiteQueenSide : board.Castling.BlackQueenSide;

        if (canCastleKingSide)
        {
            int toTile = fromTile + 2;
            Move proposedMove = new Move(fromTile, toTile);
            if (ValidateMovementPattern(board, ref proposedMove) != MoveResult.Illegal)
            {
                moves.Add(proposedMove);
            }
        }

        if (canCastleQueenSide)
        {
            int toTile = fromTile - 2;
            Move proposedMove = new Move(fromTile, toTile);
            if (ValidateMovementPattern(board, ref proposedMove) != MoveResult.Illegal)
            {
                moves.Add(proposedMove);
            }
        }

        string moveTiles = "";
        foreach (var move in moves)
        {
            moveTiles += $"{move.ToTile}, ";
        }

        return moves;
    }

    /// <summary>
    /// Generates all pseudo-legal moves for a queen by combining rook and bishop move generation.
    /// </summary>
    private List<Move> GeneratePseudoQueenMoves(BoardState board, int fromTile)
    {
        List<Move> moves = new List<Move>();

        moves.AddRange(GeneratePseudoRookMoves(board, fromTile));
        moves.AddRange(GeneratePseudoBishopMoves(board, fromTile));

        return moves;
    }

    /// <summary>
    /// Generates all pseudo-legal moves for a rook along ranks and files.
    /// </summary>
    private List<Move> GeneratePseudoRookMoves(BoardState board, int fromTile)
    {
        List<Move> moves = new List<Move>();

        GeneratePseudoSlidingMoves(board, fromTile, moves, 0, 1); // Right
        GeneratePseudoSlidingMoves(board, fromTile, moves, 0, -1); // Left
        GeneratePseudoSlidingMoves(board, fromTile, moves, 1, 0); // Up
        GeneratePseudoSlidingMoves(board, fromTile, moves, -1, 0); // Down

        return moves;
    }

    /// <summary>
    /// Generates all pseudo-legal moves for a bishop along diagonals.
    /// </summary>
    private List<Move> GeneratePseudoBishopMoves(BoardState board, int fromTile)
    {
        List<Move> moves = new List<Move>();

        GeneratePseudoSlidingMoves(board, fromTile, moves, 1, 1); // Up-Right
        GeneratePseudoSlidingMoves(board, fromTile, moves, 1, -1); // Up-Left
        GeneratePseudoSlidingMoves(board, fromTile, moves, -1, 1); // Down-Right
        GeneratePseudoSlidingMoves(board, fromTile, moves, -1, -1); // Down-Left

        return moves;
    }

    /// <summary>
    /// Generates all pseudo-legal moves for a knight using precomputed offsets.
    /// Filters out moves that land on friendly pieces or off the board.
    /// </summary>
    private List<Move> GeneratePseudoKnightMoves(BoardState board, int fromTile)
    {
        List<Move> moves = new List<Move>();

        foreach (int offset in knightOffsets)
        {
            int toTile = fromTile + offset;
            if (!IsOnBoard(toTile))
            {
                continue;
            }
            Move proposedMove = new Move(fromTile, toTile);
            if (ValidateMovementPattern(board, ref proposedMove) == MoveResult.Illegal)
            {
                continue;
            }
            if (board[toTile].IsEmpty)
            {
                moves.Add(proposedMove);
            }
            else
            {
                if (board[toTile].Color != board[fromTile].Color)
                {
                    moves.Add(proposedMove);
                }
            }
        }

        return moves;
    }

    /// <summary>
    /// Generates all pseudo-legal moves for a pawn, including single advance,
    /// double advance, diagonal captures, and en passant.
    /// Promotion moves are included but promotion type selection happens later.
    /// </summary>
    private List<Move> GeneratePseudoPawnMoves(BoardState board, int fromTile)
    {
        List<Move> moves = new List<Move>();

        // White moves "up", Black moves "down"
        int direction = (board[fromTile].Color == PieceColor.White) ? 1 : -1;

        // Single forward
        int toTile = fromTile + (8 * direction);
        Move proposedMove = new Move(fromTile, toTile);
        if (ValidateMovementPattern(board, ref proposedMove) != MoveResult.Illegal)
        {
            moves.Add(proposedMove);
        }

        // Double forward 
        toTile = fromTile + (16 * direction);
        proposedMove = new Move(fromTile, toTile);
        if (ValidateMovementPattern(board, ref proposedMove) == MoveResult.Legal)
        {
            moves.Add(proposedMove);
        }

        // Diagonal Captures and En Passant
        toTile = fromTile + (7 * direction);
        proposedMove = new Move(fromTile, toTile);
        if (ValidateMovementPattern(board, ref proposedMove) != MoveResult.Illegal)
        {
            moves.Add(proposedMove);
        }

        toTile = fromTile + (9 * direction);
        proposedMove = new Move(fromTile, toTile);
        if (ValidateMovementPattern(board, ref proposedMove) != MoveResult.Illegal)
        {
            moves.Add(proposedMove);
        }

        return moves;
    }

    /// <summary>
    /// Generates pseudo-legal sliding moves in a single direction for rooks, bishops, and queens.
    /// Stops when it hits a friendly piece (excluded) or an enemy piece (included as a capture).
    /// </summary>
    /// <param name="rowStep">Row direction per step (-1, 0, or 1).</param>
    /// <param name="colStep">Column direction per step (-1, 0, or 1).</param>
    private void GeneratePseudoSlidingMoves(BoardState board, int fromTile, List<Move> moves, int rowStep, int colStep)
    {
        int row = GetRow(fromTile);
        int col = GetCol(fromTile);

        row += rowStep;
        col += colStep;

        while (row >= 0 && row < 8 && col >= 0 && col < 8)
        {
            int toTile = row * 8 + col;
            Move move = new Move(fromTile, toTile);

            if (board[toTile].IsEmpty)
            {
                moves.Add(move);
            }
            else
            {
                if (board[toTile].Color != board[fromTile].Color)
                {
                    moves.Add(move);
                }

                break; // Can't move farther as it would capture
            }

            row += rowStep;
            col += colStep;
        }
    }

    #endregion

    #region Attack Detection

    /// <summary>
    /// Determines if a tile is under attack by any enemy piece.
    /// Checks all piece types in order.
    /// </summary>
    private bool IsTileAttacked(BoardState board, int tile, PieceColor defenderColor)
    {
        PieceColor attackerColor = (defenderColor == PieceColor.White) ? PieceColor.Black : PieceColor.White;

        return
            IsTileAttackedByPawn(board, tile, attackerColor) ||
            IsTileAttackedByKnight(board, tile, attackerColor) ||
            IsTileAttackedByBishop(board, tile, attackerColor) ||
            IsTileAttackedByRook(board, tile, attackerColor) ||
            IsTileAttackedByQueen(board, tile, attackerColor) ||
            IsTileAttackedByKing(board, tile, attackerColor);
    }

    /// <summary>
    /// Determines if a tile is attacked by an enemy pawn.
    /// Checks the two diagonal tiles a pawn of the given color would attack from.
    /// </summary>
    private bool IsTileAttackedByPawn(BoardState board, int tile, PieceColor attackerColor)
    {
        int tileRow = GetRow(tile);
        int tileCol = GetCol(tile);
        
        int dir = (attackerColor == PieceColor.White) ? -1 : 1;
        int[] pawnOffsets = { 7 * dir, 9 * dir };

        foreach (int offset in pawnOffsets)
        {
            int targetTile = tile + offset;
            if (!IsOnBoard(targetTile))
            {
                continue;
            }

            int rowDiff = Math.Abs(GetRow(targetTile) - tileRow);
            int colDiff = Math.Abs(GetCol(targetTile) - tileCol);

            if (rowDiff == 1 && colDiff == 1 &&
                board[targetTile].Type == PieceType.Pawn && board[targetTile].Color == attackerColor)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Determines if a tile is attacked by an enemy knight using precomputed offsets.
    /// </summary>
    private bool IsTileAttackedByKnight(BoardState board, int tile, PieceColor attackerColor)
    {

        int tileRow = GetRow(tile);
        int tileCol = GetCol(tile);


        foreach (int offset in knightOffsets)
        {
            int targetTile = tile + offset;

            if (!IsOnBoard(targetTile))
            {
                continue;
            }

            int targetRow = GetRow(targetTile);
            int targetCol = GetCol(targetTile);

            int rowDiff = Math.Abs(targetRow - tileRow);
            int colDiff = Math.Abs(targetCol - tileCol);

            if (((rowDiff == 2 && colDiff == 1) || (rowDiff == 1 && colDiff == 2)) &&
                board[targetTile].Type == PieceType.Knight &&
                board[targetTile].Color == attackerColor)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Determines if a tile is attacked by an enemy bishop along any diagonal.
    /// </summary>
    private bool IsTileAttackedByBishop(BoardState board, int tile, PieceColor attackerColor)
    {
        return IsTileAttackedBySliding(board, tile, attackerColor, bishopDirections, PieceType.Bishop);
    }

    /// <summary>
    /// Determines if a tile is attacked by an enemy rook along any rank or file.
    /// </summary>
    private bool IsTileAttackedByRook(BoardState board, int tile, PieceColor attackerColor)
    {
        return IsTileAttackedBySliding(board, tile, attackerColor, rookDirections, PieceType.Rook);
    }

    /// <summary>
    /// Determines if a tile is attacked by an enemy queen along any rank, file, or diagonal.
    /// </summary>
    private bool IsTileAttackedByQueen(BoardState board, int tile, PieceColor attackerColor)
    { 
        return IsTileAttackedBySliding(board, tile, attackerColor, bishopDirections, PieceType.Queen) ||
               IsTileAttackedBySliding(board, tile, attackerColor, rookDirections, PieceType.Queen);
    }

    /// <summary>
    /// Determines if a tile is attacked by an enemy king from any adjacent square.
    /// </summary>
    private bool IsTileAttackedByKing(BoardState board, int tile, PieceColor attackerColor)
    { 
        int tileRow = GetRow(tile);
        int tileCol = GetCol(tile);

        foreach (int offSet in kingOffsets)
        {
            int targetTile = tile + offSet;

            // Off board bounds, skip this tile
            if (!IsOnBoard(targetTile))
            {
                continue;
            }

            int targetRow = GetRow(targetTile);
            int targetCol = GetCol(targetTile);

            int rowDiff = Math.Abs(targetRow - tileRow);
            int colDiff = Math.Abs(targetCol - tileCol);

            if (rowDiff <= 1 && colDiff <= 1 &&
                board[targetTile].Type == PieceType.King &&
                board[targetTile].Color == attackerColor)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Shared sliding attack detection used by bishop, rook, and queen checks.
    /// Traces each direction until it hits a piece or the board edge.
    /// Returns true if the first piece encountered is an enemy of the specified types.
    /// </summary>
    /// <param name="directions">Array of [rowStep, colStep] direction pairs to trace.</param>
    /// <param name="pieceTypes">The piece types that would constitute an attack from this direction.</param>
    private bool IsTileAttackedBySliding(BoardState board, int startTile, PieceColor attackerColor, int[][] directions, params PieceType[] pieceTypes)
    {
        int startRow = GetRow(startTile);
        int startCol = GetCol(startTile);

        foreach (var dir in directions)
        {
            int row = startRow + dir[0];
            int col = startCol + dir[1];

            while (row >= 0 && row < 8 && col >= 0 && col < 8)
            {
                int tile = row * 8 + col;
                Piece piece = board[tile];

                if (!piece.IsEmpty)
                {
                    if (piece.Color == attackerColor && pieceTypes.Contains(piece.Type))
                    {
                        return true;
                    }
                    break; // blocked
                }

                row += dir[0];
                col += dir[1];
            }
        }

        return false;
    }

    /// <summary>
    /// Precomputed diagonal direction vectors used by bishop and queen attack detection.
    /// Each entry is a [rowStep, colStep] pair.
    /// </summary>
    private readonly int[][] bishopDirections = new int[][]
    {
        new int[]{ 1, -1 }, new int[]{ 1, 1 }, new int[]{ -1, -1 }, new int[]{ -1, 1 }
    };

    /// <summary>
    /// Precomputed rank/file direction vectors used by rook and queen attack detection.
    /// Each entry is a [rowStep, colStep] pair.
    /// </summary>
    private readonly int[][] rookDirections = new int[][]
    {
        new int[]{ 0, -1 }, new int[]{ 0, 1 }, new int[]{ 1, 0 }, new int[]{ -1, 0 }
    };

    #endregion

    /// <summary>
    /// Locates the tile index of the specified player's king.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown if the king cannot be found on the board.</exception>
    private int FindKingTile(BoardState board, PieceColor color)
    {
        for (int i = 0; i < 64; i++)
        {
            Piece piece = board[i];

            if (piece.Type == PieceType.King && piece.Color == color)
            {
                return i;
            }
        }

        throw new InvalidOperationException($"King of color {color} not found.");
    }

    /// <summary>
    /// Determines if a tile is empty or occupied by an enemy piece of the movingColor
    /// </summary>
    /// <remarks>
    /// Used to ensure pieces cannot capture their own side.
    /// </remarks> 
    private bool IsTileFreeOrEnemy(BoardState board, int tile, PieceColor movingColor)
    {
        return board[tile].IsEmpty || board[tile].Color != movingColor;
    }

    /// <summary>
    /// Determines if all tiles between the source and destination of move
    /// are empty for sliding pieces (rook, bishop, queen).
    /// </summary>
    /// <param name="stepOffset">Tile offset representing the sliding direction</param>
    /// <returns></returns>
    private bool IsSlidingPathClear(BoardState board, Move move, int stepOffset)
    {
        int current = move.FromTile + stepOffset;

        while (current != move.ToTile)
        {
            if (!board[current].IsEmpty)
            {
                return false;
            }

            current += stepOffset;
        }

        return IsTileFreeOrEnemy(board, move.ToTile, board[move.FromTile].Color);
    }

}