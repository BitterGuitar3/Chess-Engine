using Chess.Core;

/// <summary>
/// Executes chess moves on a <see cref="BoardState"/> without checking legality.
/// This class blindly applies the move instructions and updates board state
/// (pieces, castling rights, en passant square, promotions, etc.). 
/// </summary>
public class MoveExecutor
{
    public event Action<int, Piece> OnPieceCaptured;

    /// <summary>
    /// Applies the given <paramref name="move"/? to the specified <paramref name="board"/>
    /// </summary>
    /// <param name="board">The board state to modify</param>
    /// <param name="move">The move to execute</param>
    /// <remarks>
    /// This method does NOT perform move legality checks. THose must be handled
    /// by a separate rules engine before calling this method
    /// </remarks>
    public void Apply(BoardState board, Move move)
    {
        // Copy pieces by value to preserve original data for castling/en passant updated
        Piece movingPiece = board[move.FromTile]; // Piece being moved
        Piece capturedPiece = board[move.ToTile]; // Piece being captured (if any)

        if (capturedPiece.Type != PieceType.None)
        {
            OnPieceCaptured?.Invoke(move.ToTile, capturedPiece);
        }

        board.ApplyMove(move);

        // Update board state flags after the move
        UpdateCastlingRights(board, move, movingPiece, capturedPiece);
        UpdateEnpassantSquare(board, move, movingPiece);
    }

    /// <summary>
    /// Updates castling rights for both players after a move.
    /// </summary>
    /// <param name="board">The board being modified.</param>
    /// <param name="move">THe move that was executed.</param>
    /// <param name="movedPiece">The piece that was moved.</param>
    /// <param name="capturedPiece">The piece that was captured (if any).</param>
    private void UpdateCastlingRights(BoardState board, Move move, Piece movedPiece, Piece capturedPiece)
    {
        // If the king is moved, disable castling rights for that color
        if (movedPiece.Type == PieceType.King)
        {
            if (movedPiece.Color == PieceColor.White)
            {
                board.Castling = new CastlingRights(false, false, board.Castling.BlackKingSide, board.Castling.BlackQueenSide);
            }
            else if (movedPiece.Color == PieceColor.Black)
            {
                board.Castling = new CastlingRights(board.Castling.WhiteKingSide, board.Castling.WhiteQueenSide, false, false);
            }
        }

        //If a rook moves, disable rights for its corresponding side
        if (movedPiece.Type == PieceType.Rook)
        {
            if (movedPiece.Color == PieceColor.White)
            {
                if (move.FromTile == 0)
                {
                    board.Castling = new CastlingRights(board.Castling.WhiteKingSide, false, board.Castling.BlackKingSide, board.Castling.BlackQueenSide);
                }
                else if (move.FromTile == 7)
                {
                    board.Castling = new CastlingRights(false, board.Castling.WhiteQueenSide, board.Castling.BlackKingSide, board.Castling.BlackQueenSide);
                }
            }
            else
            {
                if (move.FromTile == 56)
                {
                    board.Castling = new CastlingRights(board.Castling.WhiteKingSide, board.Castling.WhiteQueenSide, board.Castling.BlackKingSide, false);
                }
                else if (move.FromTile == 63)
                {
                    board.Castling = new CastlingRights(board.Castling.WhiteKingSide, board.Castling.WhiteQueenSide, false, board.Castling.BlackQueenSide);
                }
            }
        }

        // If a rook is captured, update the castling rights for that side
        if (capturedPiece.Type == PieceType.Rook)
        {
            if (capturedPiece.Color == PieceColor.White)
            {
                if (move.ToTile == 0)
                {
                    board.Castling = new CastlingRights(board.Castling.WhiteKingSide, false, board.Castling.BlackKingSide, board.Castling.BlackQueenSide);
                }
                else if (move.ToTile == 7)
                {
                    board.Castling = new CastlingRights(false, board.Castling.WhiteQueenSide, board.Castling.BlackKingSide, board.Castling.BlackQueenSide);
                }
            }
            else if (capturedPiece.Color == PieceColor.Black)
            {
                if (move.ToTile == 56)
                {
                    board.Castling = new CastlingRights(board.Castling.WhiteKingSide, board.Castling.WhiteQueenSide, board.Castling.BlackKingSide, false);
                }
                else if (move.ToTile == 63)
                {
                    board.Castling = new CastlingRights(board.Castling.WhiteKingSide, board.Castling.WhiteQueenSide, false, board.Castling.BlackQueenSide);
                }
            }
        }
    }

    /// <summary>
    /// Updates the en passant target square after a move.
    /// </summary>
    /// <param name="board">The board being modified.</param>
    /// <param name="move">The move that was executed.</param>
    /// <param name="movedPiece">The piece that was moved</param>
    private void UpdateEnpassantSquare(BoardState board, Move move, Piece movedPiece)
    {
        //Default: no en passant target
        board.EnPassantTile = null;

        // Only pawns can create en passant targets
        if (movedPiece.Type == PieceType.Pawn)
        {
            int moveDelta = move.ToTile - move.FromTile;
            // Two-square pawn advance creates a new en passant target
            if (Math.Abs(moveDelta) == 16)
            {
                board.EnPassantTile = move.FromTile + (moveDelta / 2);
            }
        }
    }
}
