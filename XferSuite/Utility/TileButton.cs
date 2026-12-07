using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace XferSuite.Utility
{
    /// <summary>
    /// A main menu tile: a transparent, borderless button with an image above its text,
    /// and a feathered green glow on hover that darkens while pressed. It never draws a focus
    /// or default-button highlight, so every tile looks the same until the mouse is over it.
    /// </summary>
    public class TileButton : Button
    {
        private static readonly Color HoverGlow = Color.FromArgb(90, 39, 255, 0);
        private static readonly Color PressedGlow = Color.FromArgb(150, 20, 175, 0);
        private const int ImageTextGap = 6;

        private bool Hovered;
        private bool Pressed;
        private bool _AlwaysGlow;

        /// <summary>Shows the hover glow even when the mouse isn't over the tile, to draw attention to it</summary>
        [Category("Appearance"), DefaultValue(false)]
        public bool AlwaysGlow
        {
            get => _AlwaysGlow;
            set { _AlwaysGlow = value; Invalidate(); }
        }

        public TileButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override bool ShowFocusCues => false;

        protected override void OnMouseEnter(System.EventArgs e)
        {
            Hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(System.EventArgs e)
        {
            Hovered = false;
            Pressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                Pressed = true;
                Invalidate();
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            Pressed = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Rectangle bounds = ClientRectangle;
            ButtonRenderer.DrawParentBackground(g, bounds, this);

            if (Pressed)
                DrawGlow(g, bounds, PressedGlow);
            else if (Hovered || AlwaysGlow)
                DrawGlow(g, bounds, HoverGlow);

            // Image above text, centered together
            Size textSize = TextRenderer.MeasureText(g, Text, Font);
            int imageHeight = Image?.Height ?? 0;
            int contentHeight = imageHeight + (Image != null && Text.Length > 0 ? ImageTextGap : 0) + textSize.Height;
            int top = (bounds.Height - contentHeight) / 2;
            if (Image != null)
            {
                g.DrawImage(Image, (bounds.Width - Image.Width) / 2, top, Image.Width, Image.Height);
                top += imageHeight + ImageTextGap;
            }
            Rectangle textBounds = new Rectangle(0, top, bounds.Width, textSize.Height);
            TextRenderer.DrawText(g, Text, Font, textBounds, Enabled ? ForeColor : SystemColors.GrayText,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.SingleLine);
        }

        /// <summary>
        /// Fills the tile with <paramref name="color"/> at its center, fading to clear toward the edges
        /// </summary>
        private static void DrawGlow(Graphics g, Rectangle bounds, Color color)
        {
            // An ellipse filling the tile, so the glow fades out to nothing at the tile's edges
            RectangleF ellipse = new RectangleF(0, 0, bounds.Width, bounds.Height);
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(ellipse);
                using (PathGradientBrush glow = new PathGradientBrush(path))
                {
                    glow.CenterColor = color;
                    glow.SurroundColors = new[] { Color.FromArgb(0, color) };
                    glow.FocusScales = new PointF(0.3f, 0.3f);
                    g.FillRectangle(glow, bounds);
                }
            }
        }
    }
}
