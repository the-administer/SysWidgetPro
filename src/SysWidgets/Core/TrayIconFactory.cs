using System.Drawing;
using System.Drawing.Drawing2D;

namespace SysWidgets.Core;

/// <summary>Draws a small rounded-square "chip" glyph at runtime so the app needs no external .ico asset.</summary>
internal static class TrayIconFactory
{
    public static Icon Create()
    {
        using var bitmap = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            using var bg = new LinearGradientBrush(new Point(0, 0), new Point(32, 32), Color.FromArgb(255, 108, 140, 255), Color.FromArgb(255, 141, 224, 255));
            using var path = RoundedRect(new Rectangle(2, 2, 28, 28), 8);
            g.FillPath(bg, path);

            using var pen = new Pen(Color.FromArgb(90, 255, 255, 255), 1.4f);
            g.DrawPath(pen, path);

            using var barBrush = new SolidBrush(Color.FromArgb(235, 255, 255, 255));
            g.FillRectangle(barBrush, 9, 18, 3, 6);
            g.FillRectangle(barBrush, 14.5f, 13, 3, 11);
            g.FillRectangle(barBrush, 20, 8, 3, 16);
        }

        return Icon.FromHandle(bitmap.GetHicon());
    }

    private static GraphicsPath RoundedRect(Rectangle bounds, int radius)
    {
        int d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
