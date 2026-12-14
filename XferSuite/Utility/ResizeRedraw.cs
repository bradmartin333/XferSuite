using System;
using System.Windows.Forms;

namespace XferSuite.Utility
{
    /// <summary>
    /// Redraws a plot window once a resize is finished.
    /// </summary>
    public static class ResizeRedraw
    {
        /// <summary>
        /// Calls <paramref name="redraw"/> at the end of a drag resize, and when the size changes
        /// without a drag (maximize, restore, Windows+Arrow snap), which doesn't raise ResizeEnd.
        /// Doesn't redraw while a drag is in progress, after a move that kept the size, or while
        /// the window is minimized.
        /// </summary>
        public static void Attach(Form form, Action redraw)
        {
            bool dragging = false;
            System.Drawing.Size startSize = form.Size;
            form.ResizeBegin += (sender, e) =>
            {
                dragging = true;
                startSize = form.Size;
            };
            form.ResizeEnd += (sender, e) =>
            {
                dragging = false;
                if (form.Size != startSize) redraw();
            };
            form.SizeChanged += (sender, e) =>
            {
                if (!dragging && form.WindowState != FormWindowState.Minimized) redraw();
            };
        }
    }
}