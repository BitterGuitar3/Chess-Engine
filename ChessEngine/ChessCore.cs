namespace Chess.Core
{
    #region Enums

    // ==============================
    // ENUMERATIONS
    // ==============================

    /// <summary>
    /// Defines all possible types of chess pieces.
    /// The value <see cref="PieceType.None"/> represents an empty tile.
    /// </summary>
    public enum PieceType
    {
        None,
        King,
        Queen,
        Rook,
        Bishop,
        Knight,
        Pawn
    }

    /// <summary>
    /// Represents the color (player ownership) of a chess piece
    /// </summary>
    public enum PieceColor
    {
        White,
        Black
    }

    /// <summary>
    /// Represents the result of attempting to execute a move
    /// </summary>
    public enum MoveResult
    {
        Legal,
        Illegal,
        Promotion
    }

    /// <summary>
    /// Represents the overall state of the game.
    /// </summary>
    public enum GameState
    {
        Good,       // Normal game state. No player is in check
        Check,      // The current player's king is under attack
        Checkmate,  // The current player has no legal moves and is in check
        Stalemate   // The current player has no legal moves but is not in check
    }

    /// <summary>
    /// Represents the available piece types a pawn may promote to.
    /// </summary>
    public enum PromotionType
    {
        Queen,
        Rook,
        Bishop,
        Knight
    }

    #endregion

    #region Structs

    // ==============================
    // STRUCTS
    // ==============================

    /// <summary>
    /// Represents a single chess piece.
    /// 
    /// A piece is defined by:
    /// - Its <see cref="PieceType"/>
    /// - Its <see cref="PieceColor"/>
    /// 
    /// If <see cref="type"/> is <see cref="PieceType.None"/>,
    /// the struct represents an empty board tile.
    /// </summary>
    public readonly struct Piece
    {
        /// <summary>
        /// The type of the chess piece.
        /// </summary>
        public PieceType Type { get; }

        /// <summary>
        /// The color (owner) of the piece.
        /// </summary>
        public PieceColor Color { get; }

        /// <summary>
        /// Returns true if this piece represents an empty tile (i.e. <see cref="Type"/> is <see cref="PieceType.None">)
        /// </summary>
        public bool IsEmpty => Type == PieceType.None;

        /// <summary>
        /// Initializes a new chess piece with the specified type and color.
        /// </summary>
        /// <param name="pieceSelection">The type of the piece</param>
        /// <param name="playerColor">The color of the piece</param>
        public Piece(PieceType type, PieceColor color)
        {
            Type = type;
            Color = color;
        }

        /// <summary>
        /// Initializes a placeholder piece representing an empty tile.
        /// </summary>
        /// <param name="pieceSelection">Should be <see cref="PieceType.None"/> to represent an empty tile.</param>
        public Piece(PieceType type)
        {
            Type = type;
            Color = PieceColor.White; // Color is irrelevant when type is None
        }

        /// <summary>
        /// Returns a short string representation of the piece.
        /// Example:
        /// "WK" = White King
        /// "BN" = Black Knight
        /// "--" = Empty tile
        /// </summary>
        /// <returns></returns>
        public override string ToString()
        {
            if (Type == PieceType.None)
            {
                return "--";
            }

            char colorChar = Color == PieceColor.White ? 'w' : 'b';
            char pieceChar = Type.ToString()[0];

            if (Type == PieceType.Knight)
            {
                pieceChar = 'N';
            }

            return $"{colorChar}{pieceChar}";
        }

        /// <summary>Creates a white king piece.</summary>
        public static Piece WKing => new Piece(PieceType.King, PieceColor.White);

        /// <summary>Creates a white queen piece.</summary>
        public static Piece WQueen => new Piece(PieceType.Queen, PieceColor.White);

        /// <summary>Creates a white rook piece.</summary>
        public static Piece WRook => new Piece(PieceType.Rook, PieceColor.White);

        /// <summary>Creates a white bishop piece.</summary>
        public static Piece WBishop => new Piece(PieceType.Bishop, PieceColor.White);

        /// <summary>Creates a white knight piece.</summary>
        public static Piece WKnight => new Piece(PieceType.Knight, PieceColor.White);

        /// <summary>Creates a white pawn piece.</summary>
        public static Piece WPawn => new Piece(PieceType.Pawn, PieceColor.White);

        /// <summary>Creates a black king piece.</summary>
        public static Piece BKing => new Piece(PieceType.King, PieceColor.Black);

        /// <summary>Creates a black queen piece.</summary>
        public static Piece BQueen => new Piece(PieceType.Queen, PieceColor.Black);

        /// <summary>Creates a black rook piece.</summary>
        public static Piece BRook => new Piece(PieceType.Rook, PieceColor.Black);

        /// <summary>Creates a black bishop piece.</summary>
        public static Piece BBishop => new Piece(PieceType.Bishop, PieceColor.Black);

        /// <summary>Creates a black knight piece.</summary>
        public static Piece BKnight => new Piece(PieceType.Knight, PieceColor.Black);

        /// <summary>Creates a black pawn piece.</summary>
        public static Piece BPawn => new Piece(PieceType.Pawn, PieceColor.Black);

        /// <summary>
        /// Creates an empty piece representing an unoccupied tile.
        /// </summary>
        public static Piece Empty => new Piece(PieceType.None);
    }

    /// <summary>
    /// Represents a chess move from one tile to another
    /// 
    /// The <see cref="FromTile"/> and <see cref="ToTile"/> are set when the player selects
    /// a piece and a target tile, and are immutable after construction. 
    /// <see cref="IsCastle"/>, and <see cref="IsEnpassant"/> are mutable and are intended 
    /// to be set later by Rules Engine before the move is executed.
    /// <see cref="PromotionSelection"/> is intended to be mutable by player input handle again
    /// if a move is seen to be a promotion attempt by the Rules engine.
    /// </summary>
    public struct Move
    {
        /// <summary>
        /// The source tile index (0-63). Immutable after construction.
        /// </summary>
        public int FromTile { get; }

        /// <summary>
        /// The destination tile index (0-63). Immutable after construction
        /// </summary>
        public int ToTile { get; }

        /// <summary>
        /// The selected promotion piece, if this move promotes a pawn.
        /// Null if not a promotion. Mutable and set by Player Input Handler
        /// </summary>
        public PromotionType? PromotionSelection { get; set; }

        /// <summary>
        /// Indicates whether this move is a castling move.
        /// Mutable and set by the Rules Engine.
        /// </summary>
        public bool IsCastle { get; set; }

        /// <summary>
        /// Indicates whether this move performs an en passant capture.
        /// Mutable and set by the Rules Engine.
        /// </summary>
        public bool IsEnpassant { get; set; }

        /// <summary>
        /// Initializes a standard (non-special) move.
        /// </summary>
        /// <param name="fromTile">Source tile index (0-63).</param>
        /// <param name="toTile">Destination tile index (0-63).</param>
        public Move(int fromTile, int toTile)
        {
            FromTile = fromTile;
            ToTile = toTile;
            PromotionSelection = null;
            IsCastle = false;
            IsEnpassant = false;
        }
    }

    /// <summary>
    /// Represents the castling rights avaiable for both players.
    /// </summary>
    public readonly struct CastlingRights
    {
        /// <summary>True if White can castle king-side.</summary>
        public bool WhiteKingSide { get; }

        /// <summary>True if White can castle queen-side.</summary>
        public bool WhiteQueenSide { get; }

        /// <summary>True if Black can castle king-side.</summary>
        public bool BlackKingSide { get; }

        /// <summary>True if Black can castle Queen-side.</summary>
        public bool BlackQueenSide { get; }

        /// <summary>
        /// Initializes castling rights for both players
        /// </summary>
        public CastlingRights(bool whiteKingSide, bool whiteQueenSide, bool blackKingSide, bool blackQueenSide)
        {
            WhiteKingSide = whiteKingSide;
            WhiteQueenSide = whiteQueenSide;
            BlackKingSide = blackKingSide;
            BlackQueenSide = blackQueenSide;
        }

        /// <summary>
        /// Returns a formatted string representation of castling rights
        /// </summary>
        /// <returns></returns>
        public override string ToString()
        {
            return $"Castling Rights: \n\t\tWhite King Side - {WhiteKingSide} \n\t\tWhite Queen Side - {WhiteQueenSide} \n\t\tBlack King Side - {BlackKingSide} \n\t\tBlack Queen Side - {BlackQueenSide}";
        }
    }

    #endregion

    #region Classes

    // ==============================
    // Classes
    // ==============================

    /// <summary>
    /// Represents the complete state of a chess board at a given moment.
    /// 
    /// This includes:
    /// - Piece placement (64 tiles)
    /// - Side to move
    /// - Castling rights
    /// - En passant target square
    /// 
    /// This class acts as the central mutable state container
    /// for the chess rules engine
    /// 
    /// Note: 
    /// This class represents state only. It does not validate or generate moves.
    /// </summary>
    public class BoardState
    {
        /// <summary>
        /// Internal 64-element array storing the current board layout.
        /// 
        /// Indexing Convention:
        /// 0  = A1 (bottom-left from White's perspective)
        /// 63 = H8 (top-right from White's perspective)
        /// 
        /// This field is private to prevent uncontrolled external mutation.
        /// All board modificatios should uccur through BoardState methods.
        /// </summary>
        private readonly Piece[] _tiles;

        /// <summary>
        /// The player whose turn it is to move.
        /// </summary>
        public PieceColor SideToMove { get; set; }

        /// <summary>
        /// Current castling availability for both players.
        /// </summary>
        public CastlingRights Castling { get; set; }

        /// <summary>
        /// The tile index eligible for en passant capture.
        /// Null if no en passant capture is avaiable.
        /// </summary>
        public int? EnPassantTile { get; set; }

        /// <summary>
        /// Initializes a new board state.
        /// </summary>
        /// <param name="tiles">An array of exactly 64 pieces.</param>
        /// <param name="sideToMove">The player whose turn it is.</param>
        /// <param name="castling">Current castling rights.</param>
        /// <param name="enPassantTile">The en passant tile index, if applicable; otherwise null.</param>
        /// <exception cref="ArgumentException">Thrown if the tiles array does not contain exactly 64 elements.</exception>
        public BoardState(
            Piece[] tiles,
            PieceColor sideToMove,
            CastlingRights castling,
            int? enPassantTile = null
        )
        {
            if (tiles.Length != 64)
            {
                throw new ArgumentException("Tiles must have exactly 64 elements");
            }

            _tiles = tiles;
            SideToMove = sideToMove;
            Castling = castling;
            EnPassantTile = enPassantTile;
        }

        /// <summary>
        /// Gets the piece located at the specified board index.
        /// </summary>
        /// <param name="index">
        /// Tile index (0-63)
        /// 0 corresponds to A1, and 63 corresponds to H8
        /// </param>
        /// <returns>
        /// The <see cref="Piece"/> currently occupying the specified tile.
        /// </returns>
        /// <remarks>
        /// This indexer provides read-only acces to board tiles.
        /// TO modify board state, use <see cref="MovePiece(int, int)"/>
        /// </remarks>
        public Piece this[int index] => _tiles[index];

        /// <summary>
        /// Moves a piece from the one tile to another
        /// </summary>
        /// <param name="fromTile">Source tile index (0-63)</param>
        /// <param name="toTile">Destination tile index (0-63)</param>
        ///<remarks>
        /// This method performs a basic piece relocation and does not:
        /// - Validate move legality
        /// - Update castling rights
        /// - Handle promotion
        /// - Handle en passant captures
        /// 
        /// It is expected that move validation and rule handling
        /// occur in higher-level systems before calling this method.
        /// </remarks>
        public void MovePiece(int fromTile, int toTile)
        {
            _tiles[toTile] = _tiles[fromTile];
            _tiles[fromTile] = Piece.Empty;
        }

        /// <summary>
        /// Sets a piece on the board at the given index.
        /// </summary>
        /// <param name="index">Tile index (0-63)</param>
        /// <param name="piece">Piece to place</param>
        public void SetPiece(int index, Piece piece)
        {
            _tiles[index] = piece;
        }

        /// <summary>
        /// Applies a fully processed move to the board state.
        /// 
        /// This method assumes that the move has already been validated by the rules engine.
        /// It performs all board mutations required to complete the move, including:
        /// 
        /// - Moving the piece
        /// - Capturing the pieces
        /// - Handling en passant captures
        /// - Handling castling rook movemnet
        /// - Handling pawn promotion
        /// 
        /// This methoid does NOT:
        /// - Validate move legality
        /// - Determine if a move is castling or en passant
        /// - Determine if a move results in check or checkmate.
        /// 
        /// Those responsibilities belong to the rules engine.
        /// </summary>
        /// <param name="move">The move to apply to the board.</param>
        public void ApplyMove(Move move)
        {
            // Defensive guard: there must be a piece on the source tile
            if (this[move.FromTile].Type == PieceType.None)
            {
                return; // Early exit; the Game Master should handle this error
            }

            // Copy pieces by value to preserve original data for castling/en passant updated
            Piece movingPiece = this[move.FromTile]; // Piece being moved
            //Piece capturedPiece = this[move.ToTile]; // Piece being captured (if any)

            // Move the piece from source to destination
            this.MovePiece(move.FromTile, move.ToTile);

            // =====================================
            // Handle En Passant Capture
            // =====================================
            if (move.IsEnpassant)
            {
                // Direction depends on pawn color
                // White pawns move up the board (+8 per rank)
                // Black pawns move down the board (-8 per rank)
                int direction = movingPiece.Color == PieceColor.White ? -8 : 8;

                // The captured pawn is behind the destination tile
                int capturedTile = move.ToTile + direction;

                // Remove the captured pawn
                this.SetPiece(capturedTile, Piece.Empty);
            }

            // =====================================
            // Handle Castling
            // =====================================
            if (move.IsCastle)
            {
                int delta = move.ToTile - move.FromTile;

                // King-side castling (king moves two squares right)
                if (delta == 2)
                {
                    int rookTile = move.ToTile + 1;
                    int rookMoveToTile = move.ToTile - 1;

                    this.MovePiece(rookTile, rookMoveToTile);
                }
                // Queen-side castling (king moves two squares left)
                else if (delta == -2)
                {
                    int rookTile = move.ToTile - 2;
                    int rookMoveToTile = move.ToTile + 1;

                    this.MovePiece(rookTile, rookMoveToTile);
                }
            }

            // =====================================
            // Handle Pawn Promotion
            // =====================================
            if (move.PromotionSelection.HasValue)
            {
                PieceType type = (PieceType)move.PromotionSelection.Value;

                // Replace pawn with promoted piece
                this.SetPiece(move.ToTile, new Piece(type, movingPiece.Color));
            }
        }

        /// <summary>
        /// Creates a deep copy of the current board state.
        /// 
        /// This is useful when simulating moves in a rules engine
        /// without mutating the original board.
        /// </summary>
        /// <returns>A new <see cref="BoardState"> instance containing identical board data and game state.</returns>
        public BoardState Clone()
        {
            return new BoardState((Piece[])_tiles.Clone(), SideToMove, Castling, EnPassantTile);
        }

        /// <summary>
        /// Returns a formatted string representation of the board.
        /// 
        /// The board is printed from the perspective of the player whose turn it is to move. (For now)
        /// 
        /// Includes:
        /// - Piece layout
        /// - Rank/File lables
        /// - Side to move
        /// - Castling rights
        /// - En passant tile
        /// </summary>
        /// <returns>A human-readable representation of the board state.</returns>
        public override string ToString()
        {
            string fullBoard = "";

            // Printing board from white's POV
            if (SideToMove == PieceColor.White)
            {
                for (int i = 7; i >= 0; i--)
                {
                    fullBoard += $"{i + 1}\t";

                    for (int j = 0; j <= 7; j++)
                    {
                        int targetTile = (i * 8) + j;
                        fullBoard += $"{_tiles[targetTile]}\t";
                    }

                    fullBoard += "\n";
                }

                fullBoard += "\ta\t  b\t  c\t  d\t  e\t  f\t  g\t  h\n\n";

            }
            else // Printing board from black's POV
            {
                for (int i = 0; i <= 7; i++)
                {
                    fullBoard += $"{i + 1}\t";

                    for (int j = 7; j >= 0; j--)
                    {
                        int targetTile = (i * 8) + j;
                        fullBoard += $"{_tiles[targetTile]}\t";
                    }

                    fullBoard += "\n";
                }

                fullBoard += "\th\t  g\t  f\t  e\t  d\t  c\t  b\t  a\n\n";
            }

            // Printing additional information about the board state
            fullBoard += $"Side To Move: {SideToMove} \n{Castling}\n";

            if (EnPassantTile.HasValue)
            {
                fullBoard += $"En Passant Tile: {EnPassantTile.Value}\n";
            }
            else
            {
                fullBoard += $"En Passant Tile: null\n";
            }

            return fullBoard;
        }
    }

    /// <summary>
    /// Utility helper methods for converting and working with board indicies
    /// 
    /// These helpers convert between the internal tile index representation
    /// (0-63) and human-readable chess board coordinates such as "e4".
    /// </summary>
    public static class BoardUtils
    {
        /// <summary>
        /// Converts a tile index into standard chess notation
        /// Example: 0 -> "a1", 63 -> "h8"
        /// </summary>
        /// <param name="tile">THe tile index (0-63)</param>
        /// <returns>A string representing the board coordinate</returns>
        public static string GetBoardPos(int tile)
        {
            return $"{GetFile(tile)}{GetRank(tile)}";
        }

        /// <summary>
        /// Returns the file (column) letter for a tile index.
        /// Example: 0 -> 'a', 7 -> 'h'
        /// </summary>
        /// <param name="tile">Tile index (0-63).</param>
        /// <returns>The file character ('a' through 'h')</returns>
        /// <exception cref="System.ArgumentOutOfRangeException">Thrown if the tile index is outside the valid board range.</exception>
        public static char GetFile(int tile)
        {
            if (tile < 0)
            {
                throw new System.ArgumentOutOfRangeException(nameof(tile), "Tile cannot be less than 0");
            }
            if (tile > 63)
            {
                throw new System.ArgumentOutOfRangeException(nameof(tile), "Tile cannot be greater than 63");
            }

            int rankNum = tile % 8;

            switch (rankNum)
            {
                case 0:
                    return 'a';
                case 1:
                    return 'b';
                case 2:
                    return 'c';
                case 3:
                    return 'd';
                case 4:
                    return 'e';
                case 5:
                    return 'f';
                case 6:
                    return 'g';
                case 7:
                    return 'h';
                default:
                    throw new System.Exception("Unexpected rank number");
            }
        }

        /// <summary>
        /// Returns the rank (row) number for a tile idex.
        /// Example: 0 -> 1, 63 -> 8
        /// </summary>
        /// <param name="tile">The tile index (0-63)</param>
        /// <returns>The rank number (1-8)</returns>
        public static int GetRank(int tile)
        {
            return (tile / 8) + 1;
        }

        /// <summary>
        /// Returns the zero-based row index of a tile.
        /// Useful for internal board calculations.
        /// </summary>
        /// <param name="tile">Tile index (0-63).</param>
        /// <returns>The row index (0-7).</returns>
        public static int GetRow(int tile)
        {
            return tile / 8;
        }

        /// <summary>
        /// Returns the zero-based column index of a tile.
        /// </summary>
        /// <param name="tile">Tile index (0-63).</param>
        /// <returns>The column index (0-7).</returns>
        public static int GetCol(int tile)
        {
            return tile % 8;
        }

        /// <summary>
        /// Determines whether a tile index exists within the board bounds.
        /// </summary>
        /// <param name="tile">Tile index.</param>
        /// <returns>
        /// True if the tile is within the valid range (0-63); otherwise false.
        /// </returns>
        public static bool IsOnBoard(int tile)
        {
            return tile >= 0 && tile <= 63;
        }
    }

    #endregion
}
