using Chess.Core;


/// <summary>
/// Central controller responsible for managing the overall game flow,
/// coordinating rule validation, and move execution.
/// 
/// GameMaster acts as a bridge between:
/// - Board state
/// - Rule validation
/// - Move execution
/// </summary>
public class GameMaster
{
    #region Core Game State

    /// <summary>
    /// Current board state representing all pieces and game metadata.
    /// </summary>
    private BoardState board;

    /// <summary>
    /// Prevents any actions or input from being processed once the game has ended
    /// </summary>
    private bool isGameOver;

    /// <summary>
    /// Provides rule validation for moves and board states
    /// </summary>
    private RulesEngine rules;

    /// <summary>
    /// Responsible for applying validated moves to the board.
    /// </summary>
    private MoveExecutor executor;

    /// <summary>
    /// Public read-only access to the board state
    /// </summary>
    public BoardState Board => board;

    #endregion

    #region Events

    public event Action<GameState, string?> OnGameOver;

    #endregion

    /// <summary>
    /// Initializes the game systems and starts the match.
    /// </summary>
    public GameMaster()
    {
        // Initialize board, mods and turn context before constructing subsystems
        OnGameStart();

        rules = new RulesEngine();

        executor = new MoveExecutor();
    }

    public MoveResult TryMakeMove(Move move)
    {
        if (isGameOver)
        {
            return MoveResult.Illegal;
        }
        
        // Move already validated and only awaiting promotion selection
        if (move.PromotionSelection.HasValue)
        {
            executor.Apply(board, move);

            OnTurnEnd(move);

            return MoveResult.Legal;
        }

        switch (rules.ValidateMove(board, ref move))
        {
            case MoveResult.Legal:
                executor.Apply(board, move);

                OnTurnEnd(move);

                return MoveResult.Legal;
            case MoveResult.Promotion:
                return MoveResult.Promotion; // Move is valid, but incomplete
            case MoveResult.Illegal:
                return MoveResult.Illegal;
            default:
                return MoveResult.Illegal;
        }
    }

    /// <summary>
    /// Gets a list of all the tiles a piece can legally get to
    /// </summary>
    /// <param name="tile">The tile where a piece is at</param>
    /// <returns>A list of all legal destinations for the piece</returns>
    public List<int> GetVisibleTilesForPiece(int tile)
    {
        return rules.GetLegalDestinationTiles(board, tile);
    }

    /// <summary>
    /// Creates the default starting board for a chess match
    /// </summary>
    /// <returns></returns>
    private BoardState DefaultGame()
    {
        Piece[] tiles = SetDefaultBoard();
        PieceColor sideToMove = PieceColor.White;
        CastlingRights castling = new CastlingRights(true, true, true, true);
        int? enPassantTile = null;

        return new BoardState(tiles, sideToMove, castling, enPassantTile);
    }

    /// <summary>
    /// Initializes the pieces in their standard starting positions.
    /// </summary>
    /// <returns></returns>
    private Piece[] SetDefaultBoard()
    {
        Piece[] tiles = new Piece[64];

        // White major pieces
        tiles[0] = Piece.WRook;
        tiles[1] = Piece.WKnight;
        tiles[2] = Piece.WBishop;
        tiles[3] = Piece.WQueen;
        tiles[4] = Piece.WKing;
        tiles[5] = Piece.WBishop;
        tiles[6] = Piece.WKnight;
        tiles[7] = Piece.WRook;

        // White pawns
        for (int i = 0; i < 8; i++)
        {
            tiles[i + 8] = Piece.WPawn;
        }

        // Black pawns
        for (int i = 0; i < 8; i++)
        {
            tiles[i + 48] = Piece.BPawn;
        }

        // Black major pieces
        tiles[56] = Piece.BRook;
        tiles[57] = Piece.BKnight;
        tiles[58] = Piece.BBishop;
        tiles[59] = Piece.BQueen;
        tiles[60] = Piece.BKing;
        tiles[61] = Piece.BBishop;
        tiles[62] = Piece.BKnight;
        tiles[63] = Piece.BRook;

        return tiles;
    }

    /// <summary>
    /// Resets the game back to its initial state.
    /// Re-runs game start and turn start, then refreshes renderer.
    /// </summary>
    public void ResetBoard()
    {
        OnGameStart(); // Not at all effective but works
    }

    #region Game Flow Hooks

    /// <summary>
    /// Called when the game starts
    /// Responsible for initializing the board, loading mods from <see cref="ChessSetup">,
    /// and notifying mod hooks
    /// </summary>
    private void OnGameStart()
    {
        isGameOver = false;

        board = DefaultGame();

    }

    /// <summary>
    /// Called after the move has been executed and a turn ends.
    /// Handles:
    /// - Switching sides
    /// - Game state detection (check, checkmate, stalemate)
    /// - UI Updates
    /// 
    ///  Eventually, update to where game state evaluation and side switching are decoupled
    /// </summary>
    /// <param name="move">Move that ended the turn</param>
    private void OnTurnEnd(Move? move = null)
    {
        GameState state = EvaluateGameState();

        if (state == GameState.Checkmate)
        {
            isGameOver = true;

            // The side to move is the one that just made the move to make checkmate
            if (board.SideToMove == PieceColor.White)
            {
                OnGameOver?.Invoke(state, "White");
            }
            else
            {
                OnGameOver?.Invoke(state, "Black");
            }
        }
        else if (state == GameState.Stalemate)
        {
            isGameOver = true;
            OnGameOver?.Invoke(state, null); // null indicates no winner (draw)
        }
        else
        {
            // Normal turn end or check; switch sides
            if (board.SideToMove == PieceColor.White)
            {
                board.SideToMove = PieceColor.Black;
            }
            else
            {
                board.SideToMove = PieceColor.White;
            }
        }

    }

    /// <summary>
    /// Evaluates the curent game state from the perspective of the player
    /// who is about to move (the defender against the previous move)
    /// </summary>
    /// <returns>The current <see cref="GameState"></returns>
    private GameState EvaluateGameState()
    {
        PieceColor defender = board.SideToMove == PieceColor.White ? PieceColor.Black : PieceColor.White;

        if (rules.IsStaleMate(board, defender))
        {
            return GameState.Stalemate;
        }
        else if (rules.IsCheckMate(board, defender))
        {
            return GameState.Checkmate;
        }
        else if (rules.IsInCheck(board, defender))
        {
            return GameState.Check;
        }
        else
        {
            return GameState.Good;
        }
    }

    #endregion
}