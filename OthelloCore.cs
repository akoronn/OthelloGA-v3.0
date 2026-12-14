using System;
using System.Numerics;

readonly record struct Board
{
    public readonly ulong Player;
    public readonly ulong Opponent;

    public Board()
    {
        Player   = 0x0000000810000000; // 黒: e4, d5
        Opponent = 0x0000001008000000; // 白: d4, e5
    }

    public Board(ulong player, ulong opponent)
    {
        Player = player;
        Opponent = opponent;
    }

    public Board Swap()
    {
        return new Board(Opponent, Player);
    }
}

enum Turn
{
    Black = 1,
    White = -1,
}

enum CellState
{
    None = 0,
    Black = 1,
    White = -1
}

enum GameState 
{
    Normal,
    Pass,
    Finished,
}

static class OthelloCore
{
    // 合法手ボードの取得
    public static ulong GetLegalBoard(Board board)
    {
        ulong blank = ~(board.Player | board.Opponent);
        ulong player = board.Player;
        ulong opp = board.Opponent;
        ulong mask, tmp;
        ulong legal = 0;

        // 番兵ボード
        const ulong VerticalMask   = 0x00ffffffffffff00; // 上下
        const ulong HorizontalMask = 0x7e7e7e7e7e7e7e7e; // 左右
        const ulong DiagonalMask   = 0x007e7e7e7e7e7e00; // 斜め

        // 上 (<< 8)
        mask = opp & VerticalMask;
        tmp  = mask & (player << 8);
        tmp |= mask & (tmp << 8);
        tmp |= mask & (tmp << 8);
        tmp |= mask & (tmp << 8);
        tmp |= mask & (tmp << 8);
        tmp |= mask & (tmp << 8);
        legal |= blank & (tmp << 8);

        // 下 (>> 8)
        mask = opp & VerticalMask;
        tmp  = mask & (player >> 8);
        tmp |= mask & (tmp >> 8);
        tmp |= mask & (tmp >> 8);
        tmp |= mask & (tmp >> 8);
        tmp |= mask & (tmp >> 8);
        tmp |= mask & (tmp >> 8);
        legal |= blank & (tmp >> 8);

        // 左 (<< 1)
        mask = opp & HorizontalMask;
        tmp  = mask & (player << 1);
        tmp |= mask & (tmp << 1);
        tmp |= mask & (tmp << 1);
        tmp |= mask & (tmp << 1);
        tmp |= mask & (tmp << 1);
        tmp |= mask & (tmp << 1);
        legal |= blank & (tmp << 1);

        // 右 (>> 1)
        mask = opp & HorizontalMask;
        tmp  = mask & (player >> 1);
        tmp |= mask & (tmp >> 1);
        tmp |= mask & (tmp >> 1);
        tmp |= mask & (tmp >> 1);
        tmp |= mask & (tmp >> 1);
        tmp |= mask & (tmp >> 1);
        legal |= blank & (tmp >> 1);

        // 右上 (<< 7)
        mask = opp & DiagonalMask;
        tmp  = mask & (player << 7);
        tmp |= mask & (tmp << 7);
        tmp |= mask & (tmp << 7);
        tmp |= mask & (tmp << 7);
        tmp |= mask & (tmp << 7);
        tmp |= mask & (tmp << 7);
        legal |= blank & (tmp << 7);

        // 左下 (>> 7)
        mask = opp & DiagonalMask;
        tmp  = mask & (player >> 7);
        tmp |= mask & (tmp >> 7);
        tmp |= mask & (tmp >> 7);
        tmp |= mask & (tmp >> 7);
        tmp |= mask & (tmp >> 7);
        tmp |= mask & (tmp >> 7);
        legal |= blank & (tmp >> 7);

        // 左上 (<< 9)
        mask = opp & DiagonalMask;
        tmp  = mask & (player << 9);
        tmp |= mask & (tmp << 9);
        tmp |= mask & (tmp << 9);
        tmp |= mask & (tmp << 9);
        tmp |= mask & (tmp << 9);
        tmp |= mask & (tmp << 9);
        legal |= blank & (tmp << 9);

        // 右下 (>> 9)
        mask = opp & DiagonalMask;
        tmp  = mask & (player >> 9);
        tmp |= mask & (tmp >> 9);
        tmp |= mask & (tmp >> 9);
        tmp |= mask & (tmp >> 9);
        tmp |= mask & (tmp >> 9);
        tmp |= mask & (tmp >> 9);
        legal |= blank & (tmp >> 9);

        return legal;
    }

    private static ulong Transfer(ulong put, int k)
    {
        switch (k) 
        {
            case 0: return (put << 8) & 0xffffffffffffff00; // 上
            case 1: return (put >> 8) & 0x00ffffffffffffff; // 下
            case 2: return (put << 1) & 0xfefefefefefefefe; // 左
            case 3: return (put >> 1) & 0x7f7f7f7f7f7f7f7f; // 右
            case 4: return (put << 7) & 0x7f7f7f7f7f7f7f00; // 右上
            case 5: return (put >> 7) & 0x00fefefefefefefe; // 左下
            case 6: return (put << 9) & 0xfefefefefefefefe; // 左上
            case 7: return (put >> 9) & 0x007f7f7f7f7f7f7f; // 右下
            default: return 0;
        }
    }

    // 反転後のボード取得
    public static Board? GetReverseBoard(ulong put, Board board)
    {
        // 不正な入力
        if (BitOperations.PopCount(put) != 1) return null;
        if ((put & (board.Player | board.Opponent)) != 0) return null;
        
        // 反転場所の記録ボード
        ulong reverse = 0;

        for (int i = 0; i < 8; i++)
        {
            ulong rev = 0;
            ulong mask = Transfer(put, i);

            while ((mask != 0) && ((mask & board.Opponent) != 0))
            {
                rev |= mask;
                mask = Transfer(mask, i);
            }
            if ((mask & board.Player) != 0) reverse |= rev;
        }

        // 不正な手
        if (reverse == 0) return null;

        return new Board(
            board.Player ^ (put | reverse),
            board.Opponent ^ reverse
        );
    }

    // ゲームの状態確認
    public static GameState GetState(Board board)
    {
        if (GetLegalBoard(board) == 0)
        {
            board = board.Swap();
            if (GetLegalBoard(board) == 0) return GameState.Finished;
            return GameState.Pass;
        }
        return GameState.Normal;
    }

    // 勝敗判定
    public static (int Black, int White) GetResult(Board board, Turn nowTurn)
    {
        // 石数を取得
        int blackScore = BitOperations.PopCount(board.Player);
        int whiteScore = BitOperations.PopCount(board.Opponent);
        
        if (nowTurn == Turn.White)
        {
            int tmp = blackScore;
            blackScore = whiteScore;
            whiteScore = tmp;
        }
        
        return (blackScore, whiteScore);
    }

    // ビットボードを配列に変換
    public static CellState[,] ConvertToArray(Board board, Turn nowTurn)
    {
        ulong mask = 0x8000000000000000;
        CellState[,] boardArray = new CellState[8, 8];

        // playerを黒にする
        if (nowTurn == Turn.White) board = board.Swap();

        for (int p = 0; p < 8; p++)
        {
            for (int q = 0; q < 8; q++)
            {
                if ((board.Player & mask) != 0) boardArray[p, q] = CellState.Black;
                else if ((board.Opponent & mask) != 0) boardArray[p, q] = CellState.White;

                mask >>= 1;
            }
        }

        return boardArray;
    }

    // 配列をビットボードに変換
    public static Board? ConvertToBit(CellState[,] boardArray, Turn nowTurn)
    {
        // 配列形式チェック
        if (boardArray.GetLength(0) != 8 || boardArray.GetLength(1) != 8) return null;

        ulong mask = 0x8000000000000000;
        ulong player = 0;
        ulong opponent = 0;

        for (int p = 0; p < 8; p++)
        {
            for (int q = 0; q < 8; q++)
            {
                if (boardArray[p, q] == CellState.Black) player |= mask;
                else if (boardArray[p, q] == CellState.White) opponent |= mask;

                mask >>= 1;
            }
        }

        Board board = new Board(player, opponent);

        // playerを黒にする
        if (nowTurn == Turn.White) board = board.Swap();

        return board;
    }
}
