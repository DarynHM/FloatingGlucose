using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using static FloatingGlucose.Properties.Settings;

namespace FloatingGlucose
{
    //
    // Draws the glucose value and trend arrow straight onto the window as vector shapes,
    // sizes the window tightly around them, and lets the user resize it by dragging an edge.
    //
    public partial class FloatingGlucose
    {
        private const float BaseFontSizePt = 26f;
        // Below this the text is hard to read and the box too small to grab
        // (keep in step with numScaling.Minimum in the settings dialog)
        private const float MinScale = 0.6f;
        private const float MaxScale = 10f;
        private const string FontResourceName = "FloatingGlucose.Fonts.MonaspaceNeonFrozen-SemiBold.ttf";

        private string glucoseText = "N/A";
        private Color glucoseColor = Color.Gainsboro;
        private float displayScale = 1f;
        private int windowDpi;
        private DisplayLayout layout;

        private static FontFamily displayFamily;
        private static FontStyle displayStyle;
        private static PrivateFontCollection privateFonts;

        private sealed class DisplayLayout : IDisposable
        {
            public GraphicsPath Shapes = new GraphicsPath();
            public Size Size;

            public void Dispose() => this.Shapes.Dispose();
        }

        // The text currently shown, e.g. "6.5 ↗". A trailing arrow is drawn as a vector arrow.
        private string GlucoseText
        {
            get => this.glucoseText;
            set
            {
                if (this.glucoseText != value)
                {
                    this.glucoseText = value ?? "";
                    this.RefreshDisplay();
                }
            }
        }

        private static float ClampScale(float scale) => Math.Max(MinScale, Math.Min(MaxScale, scale));

        private void InitDisplay()
        {
            LoadDisplayFont();
            this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            this.displayScale = ClampScale(Default.GuiScalingRatio);
            this.RefreshDisplay();
        }

        // Loads the bundled open-source font, falling back to Segoe UI if it isn't there.
        private static void LoadDisplayFont()
        {
            if (displayFamily != null)
            {
                return;
            }

            try
            {
                using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(FontResourceName))
                {
                    if (stream != null)
                    {
                        byte[] bytes;
                        using (var ms = new MemoryStream())
                        {
                            stream.CopyTo(ms);
                            bytes = ms.ToArray();
                        }
                        // GDI+ needs this memory to stay valid while the font is in use, so it is never freed
                        var ptr = Marshal.AllocCoTaskMem(bytes.Length);
                        Marshal.Copy(bytes, 0, ptr, bytes.Length);
                        privateFonts = new PrivateFontCollection();
                        privateFonts.AddMemoryFont(ptr, bytes.Length);
                        displayFamily = privateFonts.Families[0];
                    }
                }
            }
            catch (Exception)
            {
                displayFamily = null;
            }

            if (displayFamily == null)
            {
                displayFamily = new FontFamily("Segoe UI");
            }
            // The bundled file is already the SemiBold weight, so use its own face rather than a synthesized bold
            displayStyle = displayFamily.IsStyleAvailable(FontStyle.Regular) ? FontStyle.Regular : FontStyle.Bold;
        }

        private void SetDisplayColor(Color color)
        {
            if (this.glucoseColor != color)
            {
                this.glucoseColor = color;
                this.Invalidate();
            }
        }

        // Rebuilds the shapes for the current text and scale, and fits the window to them.
        private void RefreshDisplay()
        {
            this.BuildLayout();
            if (this.ClientSize != this.layout.Size)
            {
                // Grow or shrink towards the screen edge the window is closest to, so a box
                // parked in a right-hand corner doesn't run off the screen when the text gets wider.
                var old = this.Bounds;
                this.ClientSize = this.layout.Size;
                var area = Screen.FromRectangle(old).WorkingArea;
                var left = old.Left;
                var top = old.Top;
                if (old.Left + old.Width / 2 > area.Left + area.Width / 2)
                {
                    left = old.Right - this.Width;
                }
                if (old.Top + old.Height / 2 > area.Top + area.Height / 2)
                {
                    top = old.Bottom - this.Height;
                }
                // and never leave the screen
                left = Math.Max(area.Left, Math.Min(left, area.Right - this.Width));
                top = Math.Max(area.Top, Math.Min(top, area.Bottom - this.Height));
                this.Location = new Point(left, top);
            }
            this.Invalidate();
        }

        // Angle (degrees, counter-clockwise from pointing right) and count for each trend arrow
        private static bool TryGetArrow(string symbol, out float angle, out int count)
        {
            count = 1;
            switch (symbol)
            {
                case "⇈": angle = 90; count = 2; return true;
                case "↑": angle = 90; return true;
                case "↗": angle = 45; return true;
                case "→": angle = 0; return true;
                case "↘": angle = -45; return true;
                case "↓": angle = -90; return true;
                case "⇊": angle = -90; count = 2; return true;
                default: angle = 0; count = 0; return false;
            }
        }

        private void BuildLayout()
        {
            var dpi = this.windowDpi > 0 ? this.windowDpi : this.DeviceDpi;
            var em = BaseFontSizePt * this.displayScale * dpi / 72f;
            var format = StringFormat.GenericTypographic;

            // Split "6.5 ↗" into the value and the trend symbol
            var value = this.glucoseText;
            var trend = "";
            var space = value.LastIndexOf(' ');
            if (space > 0 && value.Length - space == 2 && !char.IsLetterOrDigit(value[space + 1]))
            {
                trend = value.Substring(space + 1);
                value = value.Substring(0, space);
            }

            var newLayout = new DisplayLayout();

            // Size everything from the height of a digit, so the box hugs the numbers
            // rather than the font's full line height.
            RectangleF digit;
            using (var zero = new GraphicsPath())
            {
                zero.AddString("0", displayFamily, (int)displayStyle, em, PointF.Empty, format);
                digit = zero.GetBounds();
            }
            var capHeight = digit.Height;
            var margin = capHeight * 0.3f;
            var gap = capHeight * 0.3f;
            var x = margin;

            using (var text = new GraphicsPath())
            {
                text.AddString(value, displayFamily, (int)displayStyle, em, PointF.Empty, format);
                var bounds = text.GetBounds();
                if (bounds.Width > 0)
                {
                    using (var move = new Matrix())
                    {
                        move.Translate(x - bounds.Left, margin - digit.Top);
                        text.Transform(move);
                    }
                    newLayout.Shapes.AddPath(text, false);
                    x += bounds.Width;
                }
            }

            if (trend != "")
            {
                x += gap;
                if (TryGetArrow(trend, out var angle, out var count))
                {
                    var size = capHeight;
                    var step = size * 0.6f;
                    for (var i = 0; i < count; i++)
                    {
                        AddArrow(newLayout.Shapes, new PointF(x + size / 2 + i * step, margin + capHeight / 2), size, angle);
                    }
                    x += size + (count - 1) * step;
                }
                else
                {
                    // Any other symbol (e.g. "⇕" out of range) is drawn from a symbol font
                    using (var symbolFamily = new FontFamily("Segoe UI Symbol"))
                    using (var symbol = new GraphicsPath())
                    {
                        symbol.AddString(trend, symbolFamily, (int)FontStyle.Regular, em, PointF.Empty, format);
                        var bounds = symbol.GetBounds();
                        if (bounds.Width > 0)
                        {
                            using (var move = new Matrix())
                            {
                                move.Translate(x - bounds.Left, margin + (capHeight - bounds.Height) / 2 - bounds.Top);
                                symbol.Transform(move);
                            }
                            newLayout.Shapes.AddPath(symbol, false);
                            x += bounds.Width;
                        }
                    }
                }
            }

            newLayout.Size = new Size((int)Math.Ceiling(x + margin), (int)Math.Ceiling(capHeight + margin * 2));

            this.layout?.Dispose();
            this.layout = newLayout;
        }

        // Adds a solid arrow of the given size, centred on a point and rotated to an angle
        private static void AddArrow(GraphicsPath path, PointF center, float size, float angle)
        {
            var half = size / 2;
            var shaft = size * 0.17f;
            var headLength = size * 0.5f;
            var headWidth = size * 0.42f;

            var points = new[]
            {
                new PointF(-half, -shaft / 2),
                new PointF(half - headLength, -shaft / 2),
                new PointF(half - headLength, -headWidth),
                new PointF(half, 0),
                new PointF(half - headLength, headWidth),
                new PointF(half - headLength, shaft / 2),
                new PointF(-half, shaft / 2),
            };

            using (var turn = new Matrix())
            {
                turn.Translate(center.X, center.Y);
                // screen y points down, so a counter-clockwise angle is a negative rotation
                turn.Rotate(-angle);
                turn.TransformPoints(points);
            }
            path.AddPolygon(points);
        }

        //
        // DPI: the app is per-monitor DPI aware, so the text is rebuilt whenever the window
        // lands on a monitor with a different scaling factor.
        //
        private const int WM_DPICHANGED = 0x02E0;

        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr hwnd);

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                // Windows 10 1607 and later
                this.windowDpi = (int)GetDpiForWindow(this.Handle);
            }
            catch (EntryPointNotFoundException)
            {
                this.windowDpi = 0;
            }
            // InitDisplay builds the first layout if the handle is created before it runs
            if (displayFamily != null)
            {
                this.RefreshDisplay();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (this.layout == null)
            {
                return;
            }
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            using (var brush = new SolidBrush(this.glucoseColor))
            {
                e.Graphics.FillPath(brush, this.layout.Shapes);
            }
        }

        //
        // Resizing: drag any edge or corner. The window keeps its proportions and
        // the new size is saved as the GUI scaling setting.
        //
        private const int WM_NCHITTEST = 0x84;
        private const int WM_SIZING = 0x214;
        private const int WM_ENTERSIZEMOVE = 0x231;
        private const int WM_EXITSIZEMOVE = 0x232;

        private const int HTCLIENT = 1;
        private const int HTLEFT = 10, HTRIGHT = 11, HTTOP = 12, HTTOPLEFT = 13, HTTOPRIGHT = 14;
        private const int HTBOTTOM = 15, HTBOTTOMLEFT = 16, HTBOTTOMRIGHT = 17;

        private const int WMSZ_LEFT = 1, WMSZ_RIGHT = 2, WMSZ_TOP = 3, WMSZ_TOPLEFT = 4, WMSZ_TOPRIGHT = 5, WMSZ_BOTTOMLEFT = 7;

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left, Top, Right, Bottom;
        }

        private float sizingStartScale;
        private Size sizingStartSize;

        private int HitTestEdges(Point screenPoint)
        {
            var p = this.PointToClient(screenPoint);
            // Edges are a fifth of the smaller side (3-10px), so the middle always stays draggable
            var grip = Math.Max(3, Math.Min(10, Math.Min(this.Width, this.Height) / 5));
            var left = p.X < grip;
            var right = p.X >= this.Width - grip;
            var top = p.Y < grip;
            var bottom = p.Y >= this.Height - grip;

            if (top && left) return HTTOPLEFT;
            if (top && right) return HTTOPRIGHT;
            if (bottom && left) return HTBOTTOMLEFT;
            if (bottom && right) return HTBOTTOMRIGHT;
            if (left) return HTLEFT;
            if (right) return HTRIGHT;
            if (top) return HTTOP;
            if (bottom) return HTBOTTOM;
            return HTCLIENT;
        }

        protected override void WndProc(ref Message m)
        {
            switch (m.Msg)
            {
                case WM_NCHITTEST:
                    base.WndProc(ref m);
                    if (!Default.LockPosition && m.Result.ToInt32() == HTCLIENT)
                    {
                        var lp = m.LParam.ToInt64();
                        var screen = new Point((short)(lp & 0xFFFF), (short)((lp >> 16) & 0xFFFF));
                        m.Result = (IntPtr)this.HitTestEdges(screen);
                    }
                    return;

                case WM_ENTERSIZEMOVE:
                    this.sizingStartScale = this.displayScale;
                    this.sizingStartSize = this.Size;
                    break;

                case WM_SIZING:
                    {
                        var rect = (RECT)Marshal.PtrToStructure(m.LParam, typeof(RECT));
                        var edge = m.WParam.ToInt32();
                        var horizontal = edge == WMSZ_LEFT || edge == WMSZ_RIGHT;
                        var ratio = horizontal
                            ? (float)(rect.Right - rect.Left) / Math.Max(1, this.sizingStartSize.Width)
                            : (float)(rect.Bottom - rect.Top) / Math.Max(1, this.sizingStartSize.Height);

                        this.displayScale = ClampScale(this.sizingStartScale * ratio);
                        this.BuildLayout();
                        var size = this.layout.Size;

                        // keep the edge opposite the one being dragged in place
                        if (edge == WMSZ_LEFT || edge == WMSZ_TOPLEFT || edge == WMSZ_BOTTOMLEFT)
                            rect.Left = rect.Right - size.Width;
                        else
                            rect.Right = rect.Left + size.Width;

                        if (edge == WMSZ_TOP || edge == WMSZ_TOPLEFT || edge == WMSZ_TOPRIGHT)
                            rect.Top = rect.Bottom - size.Height;
                        else
                            rect.Bottom = rect.Top + size.Height;

                        Marshal.StructureToPtr(rect, m.LParam, false);
                        m.Result = (IntPtr)1;
                        return;
                    }

                case WM_DPICHANGED:
                    base.WndProc(ref m);
                    // the new DPI is in the low word of wParam (x and y are always equal)
                    this.windowDpi = m.WParam.ToInt32() & 0xFFFF;
                    this.RefreshDisplay();
                    return;

                case WM_EXITSIZEMOVE:
                    if (this.displayScale != this.sizingStartScale)
                    {
                        Default.GuiScalingRatio = (float)Math.Round(this.displayScale, 2);
                        Default.Save();
                    }
                    break;
            }
            base.WndProc(ref m);
        }
    }
}
