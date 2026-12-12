using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Chemo.Controls
{
    /// <summary>
    /// Icons drawn from Segoe Fluent Icons on Windows 11, falling back to Segoe MDL2 Assets on Windows 10 (which shares
    /// the same codepoints for these glyphs), or simple colored circles if neither font is installed.
    /// </summary>
    internal static class FluentIcons
    {
        private static readonly string[] FontNames = ["Segoe Fluent Icons", "Segoe MDL2 Assets"];
        private static readonly string? IconFont = FindFont(FontNames);

        // Menu icons
        public const string CopyGlyph = "";
        public const string OpenInNewWindowGlyph = "";
        public const string CheckMarkGlyph = "";

        // Status icon parts
        private const string Circle = "";
        private const string Checkmark = "";
        private const string InfoMark = "";
        private const string RestartMark = "";
        private const string ErrorMark = "";

        /// <summary>
        /// Returns the first font name from <paramref name="fontNames"/> that is installed, or <see langword="null"/>
        /// if none of them are.
        /// </summary>
        internal static string? FindFont(params string[] fontNames)
        {
            foreach (string fontName in fontNames)
            {
                using FontFamily? family = TryCreateFont(fontName);
                if (family is not null)
                {
                    return fontName;
                }
            }

            return null;
        }

        /// <summary>
        /// Creates an image list holding an icon for each status, keyed by the status name.
        /// </summary>
        /// <param name="size">The icon size in device pixels.</param>
        /// <param name="dark">Whether the icons are shown on a dark background.</param>
        public static ImageList CreateStatusIcons(int size, bool dark)
        {
            return CreateStatusIcons(size, dark, IconFont);
        }

        internal static ImageList CreateStatusIcons(int size, bool dark, string? fontName)
        {
            // Colors match the WinUI system fill colors for success, attention, caution, and critical.
            Color markColor = dark ? Color.FromArgb(228, 0, 0, 0) : Color.White;
            Color ok = dark ? Color.FromArgb(0x6C, 0xCB, 0x5F) : Color.FromArgb(0x0F, 0x7B, 0x0F);
            Color info = dark ? Color.FromArgb(0x60, 0xCD, 0xFF) : Color.FromArgb(0x00, 0x5F, 0xB7);
            Color restart = dark ? Color.FromArgb(0xFC, 0xE1, 0x00) : Color.FromArgb(0x9D, 0x5D, 0x00);
            Color error = dark ? Color.FromArgb(0xFF, 0x99, 0xA4) : Color.FromArgb(0xC4, 0x2B, 0x1C);

            ImageList imageList = new()
            {
                ColorDepth = ColorDepth.Depth32Bit,
                ImageSize = new Size(size, size),
            };

            // Nothing is shown until a treatment has a result.
            imageList.Images.Add(nameof(TreatmentStatus.NotStarted), new Bitmap(size, size, PixelFormat.Format32bppArgb));
            imageList.Images.Add(nameof(TreatmentStatus.Ok), Draw(size, ok, Checkmark, markColor, fontName));
            imageList.Images.Add(nameof(TreatmentStatus.Info), Draw(size, info, InfoMark, markColor, fontName));
            imageList.Images.Add(nameof(TreatmentStatus.Restart), Draw(size, restart, RestartMark, markColor, fontName));
            imageList.Images.Add(nameof(TreatmentStatus.Error), Draw(size, error, ErrorMark, markColor, fontName));

            return imageList;
        }

        private static Bitmap Draw(int size, Color circleColor, string mark, Color markColor, string? fontName)
        {
            Bitmap bitmap = new(size, size, PixelFormat.Format32bppArgb);

            using (FontFamily? family = TryCreateFont(fontName))
            using (Graphics graphics = Graphics.FromImage(bitmap))
            using (SolidBrush circleBrush = new(circleColor))
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;

                if (family is null)
                {
                    float inset = size / 32f;
                    float diameter = size - (inset * 2);
                    graphics.FillEllipse(circleBrush, inset, inset, diameter, diameter);
                }
                else
                {
                    using GraphicsPath circle = Glyph(family, Circle, size);
                    using GraphicsPath markPath = Glyph(family, mark, size);
                    using Matrix center = new();
                    using SolidBrush markBrush = new(markColor);

                    // The mark glyphs are drawn relative to the circle, so both move by the offset that centers the circle.
                    RectangleF bounds = circle.GetBounds();
                    center.Translate(((size - bounds.Width) / 2) - bounds.X, ((size - bounds.Height) / 2) - bounds.Y);
                    circle.Transform(center);
                    markPath.Transform(center);

                    graphics.FillPath(circleBrush, circle);
                    graphics.FillPath(markBrush, markPath);
                }
            }

            return bitmap;
        }

        /// <summary>
        /// Draws a single glyph from the icon font, centered, such as an icon for a menu item, or returns
        /// <see langword="null"/> if no icon font is installed.
        /// </summary>
        /// <param name="glyph">The glyph's character in Segoe Fluent Icons / Segoe MDL2 Assets.</param>
        /// <param name="size">The icon size in device pixels.</param>
        /// <param name="color">The glyph's color.</param>
        public static Bitmap? DrawGlyph(string glyph, int size, Color color)
        {
            return DrawGlyph(glyph, size, color, IconFont);
        }

        internal static Bitmap? DrawGlyph(string glyph, int size, Color color, string? fontName)
        {
            using FontFamily? family = TryCreateFont(fontName);
            if (family is null)
            {
                return null;
            }

            Bitmap bitmap = new(size, size, PixelFormat.Format32bppArgb);

            using (GraphicsPath path = Glyph(family, glyph, size))
            using (Matrix center = new())
            using (Graphics graphics = Graphics.FromImage(bitmap))
            using (SolidBrush brush = new(color))
            {
                RectangleF bounds = path.GetBounds();
                center.Translate(((size - bounds.Width) / 2) - bounds.X, ((size - bounds.Height) / 2) - bounds.Y);
                path.Transform(center);

                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.FillPath(brush, path);
            }

            return bitmap;
        }

        private static FontFamily? TryCreateFont(string? fontName)
        {
            if (string.IsNullOrEmpty(fontName))
            {
                return null;
            }

            try
            {
                return new FontFamily(fontName);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        private static GraphicsPath Glyph(FontFamily family, string glyph, int size)
        {
            GraphicsPath path = new();
            path.AddString(glyph, family, (int)FontStyle.Regular, size, PointF.Empty, StringFormat.GenericTypographic);
            return path;
        }
    }
}
