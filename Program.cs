using System;
using System.ComponentModel;

int Evaluation(Board board)
{
    return 0;
}

var othelloAI = new OthelloAI(2, Evaluation);

var board = new Board();

var put = othelloAI.GetBestMove(board);

string binary64 = Convert.ToString((long)put, 2).PadLeft(64, '0');

Console.Write($"{binary64}");