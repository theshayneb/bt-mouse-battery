using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MouseBattery
{
    /// <summary>Dark right-click menu to match the Windows 11 dark taskbar.</summary>
    internal sealed class DarkMenuRenderer : ToolStripProfessionalRenderer
    {
        private static readonly Color Text = Color.FromArgb(0xF2, 0xF2, 0xF2);
        private static readonly Color DisabledText = Color.FromArgb(0xB4, 0xB4, 0xB4);

        public DarkMenuRenderer() : base(new DarkColors())
        {
            RoundedEdges = false;
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? Text : DisabledText;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = Text;
            base.OnRenderArrow(e);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            // The stock check mark is black; draw a light one instead.
            Rectangle r = e.ImageRectangle;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var pen = new Pen(Text, 1.6f))
            {
                g.DrawLines(pen, new[]
                {
                    new PointF(r.Left + r.Width * 0.18f, r.Top + r.Height * 0.52f),
                    new PointF(r.Left + r.Width * 0.42f, r.Top + r.Height * 0.76f),
                    new PointF(r.Left + r.Width * 0.84f, r.Top + r.Height * 0.26f),
                });
            }
        }

        private sealed class DarkColors : ProfessionalColorTable
        {
            private static readonly Color Background = Color.FromArgb(0x2B, 0x2B, 0x2B);
            private static readonly Color Hover = Color.FromArgb(0x3D, 0x3D, 0x3D);
            private static readonly Color Border = Color.FromArgb(0x45, 0x45, 0x45);

            public override Color ToolStripDropDownBackground { get { return Background; } }
            public override Color ImageMarginGradientBegin { get { return Background; } }
            public override Color ImageMarginGradientMiddle { get { return Background; } }
            public override Color ImageMarginGradientEnd { get { return Background; } }
            public override Color MenuBorder { get { return Border; } }
            public override Color MenuItemBorder { get { return Hover; } }
            public override Color MenuItemSelected { get { return Hover; } }
            public override Color MenuItemSelectedGradientBegin { get { return Hover; } }
            public override Color MenuItemSelectedGradientEnd { get { return Hover; } }
            public override Color MenuItemPressedGradientBegin { get { return Hover; } }
            public override Color MenuItemPressedGradientEnd { get { return Hover; } }
            public override Color CheckBackground { get { return Background; } }
            public override Color CheckSelectedBackground { get { return Hover; } }
            public override Color CheckPressedBackground { get { return Hover; } }
            public override Color ButtonSelectedBorder { get { return Hover; } }
            public override Color SeparatorDark { get { return Border; } }
            public override Color SeparatorLight { get { return Background; } }
        }
    }
}
