using System.Numerics;
using System.Random;

public struct Move
{
    public int Score;
    public ulong Put;

    public Move() { }
};


class OthelloAI
{
    private readonly int MaxDepth;
    private readonly Func<Board, int> Evaluation;

    public OthelloAI(int maxDepth, Func<Board, int> evaluation)
    {
        MaxDepth = maxDepth;
        Evaluation = evaluation;
    }

    // 最善手を返す
    public ulong GetBestMove(Board board)
    {
        ulong playerLegal = OthelloCore.GetLegalBoard(board);
        
        // 合法手なし
        if (playerLegal == 0) return 0;

        int bestScore = -int.MaxValue;
        ulong bestPut = 0;

        ulong put = 0x8000000000000000;
        
        for (int p = 0; p < 8; p++)
        {
            for (int q = 0; q < 8; q++)
            {
                if ((put & playerLegal) != 0)
                {   
                    Board? nextBoard = OthelloCore.GetReverseBoard(put, board);
                    if (nextBoard is Board next)
                    {
                        next = next.Swap();
                        int score = -AlphaBeta(next, 1, -int.MaxValue, int.MaxValue);
                        
                        if (bestScore < score)
                        {
                            bestScore = score;
                            bestPut = put;
                        }
                    }
                    else throw new Exception("反転処理にエラーがあります。");
                }

                put >>= 1;
            }
        }

        return bestPut;
    }

    public static ulong GetRandomMove(Board board, Random random)
    {
        ulong playerLegal = OthelloCore.GetLegalBoard(board);

        // 合法手なし
        if (playerLegal == 0) return 0;

        int count = BitOperations.PopCount(playerLegal);

        int n = 0;
        int randomIndex = random.Next(count);

        ulong put = 0x8000000000000000;

        for (int p = 0; p < 8; p++)
        {
            for (int q = 0; q < 8; q++)
            {
                if ((put & playerLegal) != 0)
                {
                    if (n == randomIndex)
                    {
                        return put;
                    }

                    n += 1;
                }

                put >>= 1;
            }
        }

        throw new InvalidOperationException("ランダム手の選択に失敗しました。");
    }

    private int AlphaBeta(Board board, int depth, int alpha, int beta)
    {
        // 最大深さ到達
        if (depth == MaxDepth) return Evaluation(board);
        
        ulong playerLegal = OthelloCore.GetLegalBoard(board);
        
        if (playerLegal == 0)
        {
            ulong opponentLegal = OthelloCore.GetLegalBoard(board.Swap());
            
            // 葉ノードに到達
            if (opponentLegal == 0) return Evaluation(board);

            // パス処理
            Board passed = new Board(board.Opponent, board.Player);
            return -AlphaBeta(passed, depth + 1, -beta, -alpha);
        }

        int n = 0;
        int count = BitOperations.PopCount(playerLegal);
        Span<Move> moves = stackalloc Move[count];

        ulong put = 0x8000000000000000;
        
        // 合法手配列の生成と簡易評価
        for (int p = 0; p < 8; p++)
        {
            for (int q = 0; q < 8; q++)
            {
                if ((put & playerLegal) != 0)
                {
                    // マス評価
                    int score = CellEvaluation(put);

                    moves[n++] = new Move
                    {
                        Score = score,
                        Put = put,
                    };
                }

                put >>= 1;
            }
        }

        moves.Sort((a, b) => b.Score.CompareTo(a.Score));

        // 再帰探索
        for (int i = 0; i < n; i++)
        {
            Board? nextBoard = OthelloCore.GetReverseBoard(moves[i].Put, board);
            if (nextBoard is Board next)
            {
                next = next.Swap();
                int score = -AlphaBeta(next, depth + 1, -beta, -alpha);
                if (score > alpha) alpha = score;
                if (alpha >= beta) return alpha; // β枝刈り
            }
            else throw new Exception("反転処理にエラーがあります。");
        }

        return alpha;
    }

    // Move Ordering 用の簡易的なマス評価
    private int CellEvaluation(ulong put)
    {
        ulong CornerMask = 0x8100000000000081;
        ulong XMask      = 0x0042000000004200;

        int score = 0;

        if ((put & CornerMask) != 0) score += 100;
        if ((put & XMask) != 0) score -= 100;

        return score;
    }
}
