using System.Drawing.Drawing2D;

namespace HafizaOyunu;

/// <summary>Çevrilme animasyonlu, GDI+ ile çizilen tek bir hafıza kartı.</summary>
public class CardControl : Control
{
    public int PairId { get; }
    public bool IsFaceUp { get; private set; }
    public bool IsMatched { get; private set; }

    readonly AppTheme _theme;
    readonly int _shape;
    readonly Color _color;
    readonly System.Windows.Forms.Timer _anim = new() { Interval = 15 };
    float _angle; // 0 = arka yüz, 1 = ön yüz

    public CardControl(int pairId, AppTheme theme)
    {
        PairId = pairId;
        _theme = theme;
        // 16 benzersiz (şekil, renk) kombinasyonu: 8 şekil x 4 renk (her şekil 2 renkle)
        _shape = pairId % 8;
        _color = theme.Palette[(pairId / 8) * 2 + pairId % 2];

        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Cursor = Cursors.Hand;
        _anim.Tick += (_, _) =>
        {
            float target = IsFaceUp ? 1f : 0f;
            if (Math.Abs(_angle - target) < 0.001f) { _anim.Stop(); return; }
            _angle = Math.Clamp(_angle + Math.Sign(target - _angle) * 0.14f, 0f, 1f);
            Invalidate();
        };
    }

    public void SetFaceUp(bool up)
    {
        IsFaceUp = up;
        _anim.Start();
    }

    public void SetMatched()
    {
        IsMatched = true;
        Cursor = Cursors.Default;
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _anim.Dispose();
        base.Dispose(disposing);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        g.Clear(Parent?.BackColor ?? _theme.Back);

        float factor = Math.Max(Math.Abs(2 * _angle - 1), 0.02f);
        bool face = _angle >= 0.5f;

        g.TranslateTransform(Width / 2f, Height / 2f);
        g.ScaleTransform(factor, 1f);
        var r = new RectangleF(-(Width - 6) / 2f, -(Height - 6) / 2f, Width - 6, Height - 6);
        float radius = Math.Min(r.Width, r.Height) * 0.14f;

        using var path = RoundedRect(r, radius);
        if (face)
        {
            using var fill = new SolidBrush(Color.FromArgb(247, 245, 238));
            g.FillPath(fill, path);
            DrawShape(g, _shape, Math.Min(r.Width, r.Height) * 0.30f, _color);
            if (IsMatched)
            {
                using var tint = new SolidBrush(Color.FromArgb(70, 46, 160, 90));
                g.FillPath(tint, path);
            }
            using var pen = new Pen(IsMatched ? Color.FromArgb(46, 160, 90) : Color.FromArgb(200, 196, 185), IsMatched ? 4 : 2);
            g.DrawPath(pen, path);
        }
        else
        {
            using var fill = new LinearGradientBrush(r, ControlPaint.Light(_theme.CardBack, 0.2f), _theme.CardBack, 45f);
            g.FillPath(fill, path);
            var inner = RectangleF.Inflate(r, -r.Width * 0.12f, -r.Height * 0.12f);
            using var innerPath = RoundedRect(inner, radius * 0.7f);
            using var innerPen = new Pen(Color.FromArgb(120, Color.White), 2);
            g.DrawPath(innerPen, innerPath);
            using var font = new Font("Segoe UI", Math.Max(10f, r.Height * 0.32f), FontStyle.Bold, GraphicsUnit.Pixel);
            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            using var textBrush = new SolidBrush(Color.FromArgb(190, Color.White));
            g.DrawString("?", font, textBrush, 0, 0, sf);
            using var pen = new Pen(Color.FromArgb(40, 0, 0, 0), 2);
            g.DrawPath(pen, path);
        }
    }

    static GraphicsPath RoundedRect(RectangleF r, float radius)
    {
        float d = radius * 2;
        var p = new GraphicsPath();
        p.AddArc(r.Left, r.Top, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Top, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    /// <summary>Merkezi (0,0) olan, yarıçapı r olan şekil çizer.</summary>
    static void DrawShape(Graphics g, int shape, float r, Color color)
    {
        using var brush = new SolidBrush(color);
        using var path = new GraphicsPath();
        switch (shape)
        {
            case 0: // daire
                path.AddEllipse(-r, -r, 2 * r, 2 * r);
                break;
            case 1: // kare
                path.AddRectangle(new RectangleF(-r * 0.85f, -r * 0.85f, r * 1.7f, r * 1.7f));
                break;
            case 2: // üçgen
                path.AddPolygon(new[] { new PointF(0, -r), new PointF(r, r * 0.8f), new PointF(-r, r * 0.8f) });
                break;
            case 3: // baklava
                path.AddPolygon(new[] { new PointF(0, -r), new PointF(r * 0.8f, 0), new PointF(0, r), new PointF(-r * 0.8f, 0) });
                break;
            case 4: // yıldız
            {
                var pts = new PointF[10];
                for (int i = 0; i < 10; i++)
                {
                    double a = -Math.PI / 2 + i * Math.PI / 5;
                    float rad = i % 2 == 0 ? r : r * 0.42f;
                    pts[i] = new PointF((float)(Math.Cos(a) * rad), (float)(Math.Sin(a) * rad));
                }
                path.AddPolygon(pts);
                break;
            }
            case 5: // kalp
            {
                var pts = new PointF[72];
                for (int i = 0; i < pts.Length; i++)
                {
                    double t = i * 2 * Math.PI / pts.Length;
                    double x = 16 * Math.Pow(Math.Sin(t), 3);
                    double y = 13 * Math.Cos(t) - 5 * Math.Cos(2 * t) - 2 * Math.Cos(3 * t) - Math.Cos(4 * t);
                    pts[i] = new PointF((float)(x / 17 * r), (float)(-y / 17 * r));
                }
                path.AddPolygon(pts);
                break;
            }
            case 6: // artı
            {
                float a = r * 0.34f;
                path.AddPolygon(new[]
                {
                    new PointF(-a, -r), new PointF(a, -r), new PointF(a, -a), new PointF(r, -a),
                    new PointF(r, a), new PointF(a, a), new PointF(a, r), new PointF(-a, r),
                    new PointF(-a, a), new PointF(-r, a), new PointF(-r, -a), new PointF(-a, -a),
                });
                break;
            }
            default: // altıgen
            {
                var pts = new PointF[6];
                for (int i = 0; i < 6; i++)
                {
                    double a = Math.PI / 6 + i * Math.PI / 3;
                    pts[i] = new PointF((float)(Math.Cos(a) * r), (float)(Math.Sin(a) * r));
                }
                path.AddPolygon(pts);
                break;
            }
        }
        g.FillPath(brush, path);
        using var outline = new Pen(Color.FromArgb(70, 0, 0, 0), 2);
        g.DrawPath(outline, path);
    }
}
