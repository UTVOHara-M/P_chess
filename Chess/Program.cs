using System;
using System.Runtime.InteropServices;

namespace ChessConsole
{
    class Program
    {
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool SetConsoleOutputCP(uint wCodepageID);

        static ChessBoard board = new ChessBoard();
        static bool whiteTurn = true;

        static void Main()
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                Console.OutputEncoding = System.Text.Encoding.UTF8;
                SetConsoleOutputCP(65001);
            }

            Console.CursorVisible = false;

            while (true)
            {
                Console.Clear();
                board.Draw();
                Console.WriteLine();
                Console.WriteLine(whiteTurn ? "ХОД БЕЛЫХ K" : "ХОД ЧЁРНЫХ k");
                Console.WriteLine("Введите ход (e2e4) или 'exit'");

                string? input = Console.ReadLine()?.Trim().ToLower();
                if (input == "exit") break;
                if (input?.Length != 4)
                {
                    Console.WriteLine("Неверный формат!");
                    Console.ReadKey();
                    continue;
                }

                var from = Parse(input.Substring(0, 2));
                var to   = Parse(input.Substring(2, 2));

                if (!from.HasValue || !to.HasValue)
                {
                    Console.WriteLine("Неправильные координаты!");
                    Console.ReadKey();
                    continue;
                }

                if (board.MakeMove(from.Value.x, from.Value.y, to.Value.x, to.Value.y, whiteTurn))
                    whiteTurn = !whiteTurn;
                else
                {
                    Console.WriteLine("Ход невозможен!");
                    Console.ReadKey();
                }

                if (board.IsCheckmate(!whiteTurn))
                {
                    Console.Clear();
                    board.Draw();
                    Console.WriteLine($"\nШАХ И МАТ! Победили {(whiteTurn ? "БЕЛЫЕ K" : "ЧЁРНЫЕ k")}");
                    Console.ReadKey();
                    break;
                }
            }
        }

        static (int x, int y)? Parse(string s)
        {
            if (s.Length != 2) return null;
            int x = s[0] - 'a';
            int y = 8 - (s[1] - '0');
            return (x >= 0 && x < 8 && y >= 0 && y < 8) ? (x, y) : null;
        }
    }

    class ChessBoard
    {
        internal Piece?[,] board = new Piece[8, 8];
        public Piece? this[int x, int y]
        {
            get => (x >= 0 && x < 8 && y >= 0 && y < 8) ? board[x, y] : null;
            set { if (x >= 0 && x < 8 && y >= 0 && y < 8) board[x, y] = value; }
        }
        public (int x, int y)? enPassantTarget = null;

        public ChessBoard()
        {
            Put(0, 7, new Rook(true));   Put(7, 7, new Rook(true));
            Put(1, 7, new Knight(true)); Put(6, 7, new Knight(true));
            Put(2, 7, new Bishop(true)); Put(5, 7, new Bishop(true));
            Put(3, 7, new Queen(true));  Put(4, 7, new King(true));
            for (int x = 0; x < 8; x++) Put(x, 6, new Pawn(true));

            Put(0, 0, new Rook(false));   Put(7, 0, new Rook(false));
            Put(1, 0, new Knight(false)); Put(6, 0, new Knight(false));
            Put(2, 0, new Bishop(false)); Put(5, 0, new Bishop(false));
            Put(3, 0, new Queen(false));  Put(4, 0, new King(false));
            for (int x = 0; x < 8; x++) Put(x, 1, new Pawn(false));
        }

        void Put(int x, int y, Piece p) { p.Board = this; p.X = x; p.Y = y; board[x, y] = p; }

        public void Draw()
        {
            Console.Write("   ");
            for (int x = 0; x < 8; x++) Console.Write($" { (char)('a' + x) } ");
            Console.WriteLine();

            for (int y = 0; y < 8; y++)
            {
                Console.Write($" {8 - y} ");
                for (int x = 0; x < 8; x++)
                {
                    Console.BackgroundColor = (x + y) % 2 == 0 ? ConsoleColor.DarkGray : ConsoleColor.Gray;
                    string sym = this[x, y]?.Symbol ?? "·";
                    Console.ForegroundColor = this[x, y]?.IsWhite == true ? ConsoleColor.White : ConsoleColor.Black;
                    Console.Write($" {sym} ");
                }
                Console.ResetColor();
                Console.WriteLine($" {8 - y}");
            }
            Console.Write("   ");
            for (int x = 0; x < 8; x++) Console.Write($" { (char)('a' + x) } ");
            Console.WriteLine();
        }

        public bool MakeMove(int fx, int fy, int tx, int ty, bool white)
        {
            var piece = this[fx, fy];
            if (piece == null || piece.IsWhite != white || !piece.CanMove(tx, ty)) return false;

            if (piece is King && Math.Abs(tx - fx) == 2)
            {
                int rookX = tx > fx ? 7 : 0;
                int newRookX = tx > fx ? tx - 1 : tx + 1;
                var rook = this[rookX, fy] as Rook;
                if (rook != null && !piece.HasMoved && !rook.HasMoved && IsPathClear(fx, fy, rookX, fy))
                {
                    this[rookX, fy] = null;
                    this[newRookX, fy] = rook;
                    rook.X = newRookX;
                }
            }

            if (piece is Pawn && enPassantTarget == (tx, ty))
                this[tx, ty + (white ? 1 : -1)] = null;

            this[tx, ty] = piece;
            this[fx, fy] = null;
            piece.X = tx; piece.Y = ty;
            piece.HasMoved = true;

            if (piece is Pawn && (ty == 0 || ty == 7))
                this[tx, ty] = new Queen(white) { Board = this, X = tx, Y = ty };

            enPassantTarget = null;
            if (piece is Pawn && Math.Abs(ty - fy) == 2)
                enPassantTarget = (fx, (fy + ty) / 2);

            return true;
        }

        public bool IsPathClear(int x1, int y1, int x2, int y2)
        {
            int dx = Math.Sign(x2 - x1);
            int dy = Math.Sign(y2 - y1);
            int x = x1 + dx, y = y1 + dy;
            while (x != x2 || y != y2)
            {
                if (this[x, y] != null) return false;
                x += dx; y += dy;
            }
            return true;
        }

        public bool IsSquareAttacked(int x, int y, bool byWhite)
        {
            for (int ix = 0; ix < 8; ix++)
                for (int iy = 0; iy < 8; iy++)
                {
                    var p = this[ix, iy];
                    if (p != null && p.IsWhite == byWhite && p.CanMove(x, y))
                        return true;
                }
            return false;
        }

        public (int x, int y) FindKing(bool white)
        {
            for (int x = 0; x < 8; x++)
                for (int y = 0; y < 8; y++)
                    if (this[x, y] is King k && k.IsWhite == white)
                        return (x, y);
            return (4, 7);
        }

        public bool IsCheckmate(bool whiteToMove)
        {
            var king = FindKing(whiteToMove);
            if (!IsSquareAttacked(king.x, king.y, !whiteToMove)) return false;

            for (int fx = 0; fx < 8; fx++)
                for (int fy = 0; fy < 8; fy++)
                {
                    var p = this[fx, fy];
                    if (p != null && p.IsWhite == whiteToMove)
                        for (int tx = 0; tx < 8; tx++)
                            for (int ty = 0; ty < 8; ty++)
                                if (p.CanMove(tx, ty))
                                {
                                    var saved = this[tx, ty];
                                    this[tx, ty] = p;
                                    this[fx, fy] = null;
                                    bool still = IsSquareAttacked(king.x, king.y, !whiteToMove);
                                    this[fx, fy] = p;
                                    this[tx, ty] = saved;
                                    if (!still) return false;
                                }
                }
            return true;
        }
    }

    abstract class Piece
    {
        public ChessBoard Board { get; set; } = null!;
        public int X { get; set; }
        public int Y { get; set; }
        public bool IsWhite { get; }
        public bool HasMoved { get; set; } = false;
        public abstract string Symbol { get; }
        protected Piece(bool white) => IsWhite = white;
        public abstract bool CanMove(int toX, int toY);
    }

    class King   : Piece { public King(bool w) : base(w) { } public override string Symbol => IsWhite ? "K" : "k"; public override bool CanMove(int tx, int ty) { int dx = Math.Abs(tx - X), dy = Math.Abs(ty - Y); return dx <= 1 && dy <= 1 || (dy == 0 && dx == 2 && !HasMoved && Board.IsPathClear(X, Y, tx > X ? 7 : 0, Y)); } }
    class Queen  : Piece { public Queen(bool w) : base(w) { } public override string Symbol => IsWhite ? "Q" : "q"; public override bool CanMove(int tx, int ty) => Rook.Move(Board, X, Y, tx, ty, IsWhite) || Bishop.Move(Board, X, Y, tx, ty, IsWhite); }
    class Rook   : Piece { public Rook(bool w) : base(w) { } public override string Symbol => IsWhite ? "R" : "r"; public override bool CanMove(int tx, int ty) => Move(Board, X, Y, tx, ty, IsWhite); public static bool Move(ChessBoard b, int fx, int fy, int tx, int ty, bool white) { return (fx == tx || fy == ty) && b.IsPathClear(fx, fy, tx, ty) && (b[tx, ty] == null || b[tx, ty]!.IsWhite != white); } }
    class Bishop : Piece { public Bishop(bool w) : base(w) { } public override string Symbol => IsWhite ? "B" : "b"; public override bool CanMove(int tx, int ty) => Move(Board, X, Y, tx, ty, IsWhite); public static bool Move(ChessBoard b, int fx, int fy, int tx, int ty, bool white) { return Math.Abs(tx - fx) == Math.Abs(ty - fy) && b.IsPathClear(fx, fy, tx, ty) && (b[tx, ty] == null || b[tx, ty]!.IsWhite != white); } }
    class Knight : Piece { public Knight(bool w) : base(w) { } public override string Symbol => IsWhite ? "N" : "n"; public override bool CanMove(int tx, int ty) { int dx = Math.Abs(tx - X), dy = Math.Abs(ty - Y); return (dx == 2 && dy == 1 || dx == 1 && dy == 2) && (Board[tx, ty] == null || Board[tx, ty]!.IsWhite != IsWhite); } }
    class Pawn   : Piece
    {
        public Pawn(bool w) : base(w) { }
        public override string Symbol => IsWhite ? "P" : "p";
        public override bool CanMove(int tx, int ty)
        {
            int dir = IsWhite ? -1 : 1;
            int start = IsWhite ? 6 : 1;
            if (tx == X && Board[tx, ty] == null)
            {
                if (ty == Y + dir) return true;
                if (Y == start && ty == Y + 2 * dir && Board[X, Y + dir] == null) return true;
            }
            if (Math.Abs(tx - X) == 1 && ty == Y + dir)
            {
                if (Board[tx, ty] != null && Board[tx, ty]!.IsWhite != IsWhite) return true;
                if (Board.enPassantTarget == (tx, ty)) return true;
            }
            return false;
        }
    }
}