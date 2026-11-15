using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MouseBattery
{
    /// <summary>Draws the tray icon: a mouse outline whose fill drains with the battery.</summary>
    internal static class IconRenderer
    {
        public const int AmberAt = 30;
        public const int RedAt = 15;

        public static Icon Render(int? level, bool lightTaskbar)
        {
            int s = Math.Max(16, SystemInformation.SmallIconSize.Width);

            using (var bmp = new Bitmap(s, s, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.Clear(Color.Transparent);

                    float stroke = Math.Max(1.2f, s / 13f);
                    float w = s * 0.62f;
                    float h = s * 0.96f;
                    var outer = new RectangleF((s - w) / 2f, (s - h) / 2f, w, h);
                    outer.Inflate(-stroke / 2f, -stroke / 2f);

                    if (level.HasValue)
                    {
                        float gap = stroke * 1.4f;
                        RectangleF inner = RectangleF.Inflate(outer, -gap, -gap);
                        float fill = inner.Height * level.Value / 100f;
                        if (level.Value > 0)
                        {
                            fill = Math.Max(fill, stroke * 1.5f); // keep a sliver visible
                        }

                        using (GraphicsPath innerPath = Pill(inner))
                        using (var brush = new SolidBrush(LevelColor(level.Value, lightTaskbar)))
                        {
                            g.SetClip(innerPath);
                            g.FillRectangle(brush, inner.X, inner.Bottom - fill, inner.Width, fill);
                            g.ResetClip();
                        }
                    }

                    Color outline = !level.HasValue
                        ? Color.FromArgb(140, 140, 140)
                        : lightTaskbar ? Color.FromArgb(28, 28, 28) : Color.White;

                    using (GraphicsPath outerPath = Pill(outer))
                    using (var pen = new Pen(outline, stroke))
                    {
                        g.DrawPath(pen, outerPath);
                    }
                }

                IntPtr handle = bmp.GetHicon();
                try
                {
                    using (Icon temp = Icon.FromHandle(handle))
                    {
                        return (Icon)temp.Clone(); // the clone owns its own handle
                    }
                }
                finally
                {
                    DestroyIcon(handle);
                }
            }
        }

        public static Color LevelColor(int level, bool lightTaskbar)
        {
            if (level <= RedAt)
            {
                return lightTaskbar ? Color.FromArgb(0xD9, 0x30, 0x25) : Color.FromArgb(0xFF, 0x70, 0x60);
            }
            if (level <= AmberAt)
            {
                return lightTaskbar ? Color.FromArgb(0xC2, 0x7C, 0x00) : Color.FromArgb(0xF5, 0xB8, 0x3D);
            }
            return lightTaskbar ? Color.FromArgb(0x2E, 0x9E, 0x3A) : Color.FromArgb(0x6C, 0xCB, 0x5F);
        }

        private static GraphicsPath Pill(RectangleF r)
        {
            float d = Math.Min(r.Width, r.Height);
            var path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 180);
            path.AddArc(r.X, r.Bottom - d, d, d, 0, 180);
            path.CloseFigure();
            return path;
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DestroyIcon(IntPtr handle);
    }
}
