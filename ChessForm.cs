using System;
using System.Drawing;
using System.Windows.Forms;

namespace Chess
{
    public partial class Form1 : Form
    {
        private readonly ChessBoard board = new();
        private (int x, int y)? selected = null;
        private (int fx, int fy, int tx, int ty)? lastMove = null;

        public Form1()
        {
            Text = "Шахматы — отдельное окно";
            Size = new Size(900, 950);
            StartPosition = FormStartPosition.CenterScreen;
            DoubleBuffered = true;
            BackColor = Color.FromArgb(40, 40, 40);

            MouseClick += (s, e) =>
            {
                int size = 100;
                int offsetX = (ClientSize.Width - 800) / 2;
                int offsetY = (ClientSize.Height - 800 - 60) / 2 + 40;

                int x = (e.X - offsetX) / size;
                int y = (e.Y - offsetY) / size;

                if (x < 0 || x > 7 || y < 0 || y > 7)
                {
                    selected = null;
                    Invalidate();
                    return;
                }

                var piece = board[x, y];
                bool whiteTurn = board.WhiteToMove;

                if (selected == null)
                {
                    if (piece != null && piece.IsWhite == whiteTurn)
                        selected = (x, y);
                }
                else
                {
                    var (sx, sy) = selected.Value;
                    if (board.MakeMove(sx, sy, x, y, whiteTurn))
                    {
                        lastMove = (sx, sy, x, y);
                        selected = null;
                    }
                    else if (piece != null && piece.IsWhite == whiteTurn)
                    {
                        selected = (x, y);
                    }
                    else
                    {
                        selected = null;
                    }
                }
                Invalidate();
            };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            int size = 100;
            int offsetX = (ClientSize.Width - 800) / 2;
            int offsetY = (ClientSize.Height - 800 - 60) / 2 + 40;

            // Рисуем доску
            for (int x = 0; x < 8; x++)
                for (int y = 0; y < 8; y++)
                {
                    var rect = new Rectangle(offsetX + x * size, offsetY + y * size, size, size);
                    g.FillRectangle((x + y) % 2 == 0 ? Brushes.Beige : Brushes.SaddleBrown, rect);
                    g.DrawRectangle(Pens.Black, rect);
                }

            // Подсветка последнего хода
            if (lastMove.HasValue)
            {
                var (fx, fy, tx, ty) = lastMove.Value;
                g.FillEllipse(new SolidBrush(Color.FromArgb(100, 255, 255, 0)),
                    offsetX + fx * size + 10, offsetY + fy * size + 10, size - 20, size - 20);
                g.FillEllipse(new SolidBrush(Color.FromArgb(150, 255, 255, 0)),
                    offsetX + tx * size + 10, offsetY + ty * size + 10, size - 20, size - 20);
            }

            // Подсветка выбранной фигуры
            if (selected.HasValue)
            {
                var (x, y) = selected.Value;
                g.FillEllipse(Brushes.LimeGreen,
                    offsetX + x * size + 15, offsetY + y * size + 15, size - 30, size - 30);
            }

            // Возможные ходы
            if (selected.HasValue)
            {
                var (sx, sy) = selected.Value;
                var p = board[sx, sy];
                if (p != null)
                    for (int x = 0; x < 8; x++)
                        for (int y = 0; y < 8; y++)
                            if (p.CanMove(x, y))
                                g.FillEllipse(Brushes.Cyan,
                                    offsetX + x * size + size / 2 - 15,
                                    offsetY + y * size + size / 2 - 15, 30, 30);
            }

            // Рисуем фигуры
            for (int x = 0; x < 8; x++)
                for (int y = 0; y < 8; y++)
                {
                    var p = board[x, y];
                    if (p == null) continue;

                    string symbol = p.Symbol;
                    var font = new Font("Segoe UI Emoji", 60, FontStyle.Bold);
                    var point = new PointF(offsetX + x * size + 12, offsetY + y * size - 18);

                    // Тень
                    g.DrawString(symbol, font, Brushes.Black, point.X + 3, point.Y + 3);
                    // Фигура
                    g.DrawString(symbol, font, Brushes.Gold, point);
                }

            // Чей ход
            g.DrawString(board.WhiteToMove ? "ХОД БЕЛЫХ K" : "ХОД ЧЁРНЫХ k",
                new Font("Arial", 32, FontStyle.Bold), Brushes.White,
                ClientSize.Width / 2 - 150, 20);

            // Мат!
            if (board.IsCheckmate(!board.WhiteToMove))
            {
                g.FillRectangle(new SolidBrush(Color.FromArgb(200, 100, 0, 0)), 0, 0, Width, Height);
                g.DrawString("ШАХ И МАТ!\n" + (board.WhiteToMove ? "ПОБЕДИЛИ БЕЛЫЕ K" : "ПОБЕДИЛИ ЧЁРНЫЕ k"),
                    new Font("Arial", 60, FontStyle.Bold), Brushes.Yellow,
                    ClientSize.Width / 2 - 400, ClientSize.Height / 2 - 100);
            }
        }
    }

    // ←←← ВСЯ ЛОГИКА ШАХМАТ (тот же движок, что и в консоли)
    public class ChessBoard
    {
        internal Piece?[,] b = new Piece[8, 8];
        public bool WhiteToMove { get; private set; } = true;
        public (int x, int y)? EnPassant { get; private set; }

        public Piece? this[int x, int y]
        {
            get => x >= 0 && x < 8 && y >= 0 && y < 8 ? b[x, y] : null;
            set => b[x, y] = value;
        }

        public ChessBoard()
        {
            void P(int x, int y, Piece p) { p.Board = this; p.X = x; p.Y = y; b[x, y] = p; }

            // Белые
            P(0,7,new Rook(true));   P(1,7,new Knight(true)); P(2,7,new Bishop(true));
            P(3,7,new Queen(true));  P(4,7,new King(true));   P(5,7,new Bishop(true));
            P(6,7,new Knight(true)); P(7,7,new Rook(true));
            for (int i = 0; i < 8; i++) P(i,6,new Pawn(true));

            // Чёрные
            P(0,0,new Rook(false));  P(1,0,new Knight(false)); P(2,0,new Bishop(false));
            P(3,0,new Queen(false)); P(4,0,new King(false));   P(5,0,new Bishop(false));
            P(6,0,new Knight(false)); P(7,0,new Rook(false));
            for (int i = 0; i < 8; i++) P(i,1,new Pawn(false));
        }

        public bool MakeMove(int fx, int fy, int tx, int ty, bool white)
        {
            var p = this[fx, fy];
            if (p == null || p.IsWhite != white || !p.CanMove(tx, ty)) return false;

            if (p is Pawn && EnPassant == (tx, ty))
                this[tx, ty + (white ? 1 : -1)] = null;

            if (p is King && Math.Abs(tx - fx) == 2)
            {
                int rx = tx > fx ? 7 : 0;
                int nrx = tx > fx ? 5 : 3;
                var rook = this[rx, fy];
                if (rook != null) { this[nrx, fy] = rook; this[rx, fy] = null; rook.X = nrx; }
            }

            this[tx, ty] = p;
            this[fx, fy] = null;
            p.X = tx; p.Y = ty;
            p.HasMoved = true;

            if (p is Pawn && Math.Abs(ty - fy) == 2)
                EnPassant = (fx, (fy + ty) / 2);
            else
                EnPassant = null;

            if (p is Pawn && (ty == 0 || ty == 7))
                this[tx, ty] = new Queen(white) { Board = this, X = tx, Y = ty };

            WhiteToMove = !WhiteToMove;
            return true;
        }

        public bool IsCheckmate(bool white) => IsInCheck(white) && !HasAnyMove(white);
        public bool IsInCheck(bool white) => IsAttacked(FindKing(white), !white);
        public bool HasAnyMove(bool white)
        {
            for (int x = 0; x < 8; x++)
                for (int y = 0; y < 8; y++)
                    if (this[x, y]?.IsWhite == white)
                        for (int tx = 0; tx < 8; tx++)
                            for (int ty = 0; ty < 8; ty++)
                                if (this[x, y]!.CanMove(tx, ty))
                                    return true;
            return false;
        }

        public bool IsAttacked((int x, int y) pos, bool byWhite)
        {
            for (int x = 0; x < 8; x++)
                for (int y = 0; y < 8; y++)
                    if (this[x, y]?.IsWhite == byWhite && this[x, y]!.CanMove(pos.x, pos.y))
                        return true;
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
    }

    public abstract class Piece
    {
        public ChessBoard Board { get; set; } = null!;
        public int X { get; set; }
        public int Y { get; set; }
        public bool IsWhite { get; }
        public bool HasMoved { get; set; }
        public abstract string Symbol { get; }
        protected Piece(bool white) => IsWhite = white;
        public abstract bool CanMove(int tx, int ty);
    }

    class King   : Piece { public King(bool w) : base(w) { } public override string Symbol => IsWhite ? "K" : "k"; public override bool CanMove(int tx, int ty) => Math.Max(Math.Abs(tx-X), Math.Abs(ty-Y)) <= 1 || (Math.Abs(tx-X)==2 && ty==Y && !HasMoved); }
    class Queen  : Piece { public Queen(bool w) : base(w) { } public override string Symbol => IsWhite ? "Q" : "q"; public override bool CanMove(int tx, int ty) => Rook.Move(Board,X,Y,tx,ty,IsWhite) || Bishop.Move(Board,X,Y,tx,ty,IsWhite); }
    class Rook   : Piece { public Rook(bool w) : base(w) { } public override string Symbol => IsWhite ? "R" : "r"; public override bool CanMove(int tx, int ty) => Move(Board,X,Y,tx,ty,IsWhite); public static bool Move(ChessBoard b,int fx,int fy,int tx,int ty,bool w) => (fx==tx || fy==ty) && b.IsPathClear(fx,fy,tx,ty) && (b[tx,ty]==null || b[tx,ty]!.IsWhite!=w); }
    class Bishop : Piece { public Bishop(bool w) : base(w) { } public override string Symbol => IsWhite ? "B" : "b"; public override bool CanMove(int tx, int ty) => Move(Board,X,Y,tx,ty,IsWhite); public static bool Move(ChessBoard b,int fx,int fy,int tx,int ty,bool w) => Math.Abs(tx-fx)==Math.Abs(ty-fy) && b.IsPathClear(fx,fy,tx,ty) && (b[tx,ty]==null || b[tx,ty]!.IsWhite!=w); }
    class Knight : Piece { public Knight(bool w) : base(w) { } public override string Symbol => IsWhite ? "N" : "n"; public override bool CanMove(int tx, int ty) { int dx=Math.Abs(tx-X), dy=Math.Abs(ty-Y); return (dx==1&&dy==2||dx==2&&dy==1) && (Board[tx,ty]==null || Board[tx,ty]!.IsWhite!=IsWhite); } }
    class Pawn   : Piece { public Pawn(bool w) : base(w) { } public override string Symbol => IsWhite ? "P" : "p"; public override bool CanMove(int tx, int ty) { int dir=IsWhite?-1:1; if (tx==X && Board[tx,ty]==null) { if (ty==Y+dir) return true; if ((IsWhite?Y==6:Y==1) && ty==Y+2*dir && Board[X,Y+dir]==null) return true; } return Math.Abs(tx-X)==1 && ty==Y+dir && (Board[tx,ty]!=null && Board[tx,ty]!.IsWhite!=IsWhite || Board.EnPassant==(tx,ty)); } }

    public static class Ext
    {
        public static bool IsPathClear(this ChessBoard b, int x1, int y1, int x2, int y2)
        {
            int dx = Math.Sign(x2 - x1), dy = Math.Sign(y2 - y1);
            int x = x1 + dx, y = y1 + dy;
            while (x != x2 || y != y2)
            {
                if (b[x, y] != null) return false;
                x += dx; y += dy;
            }
            return true;
        }
    }
}