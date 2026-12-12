using Chemo.Controls;
using System.Drawing;
using System.Windows.Forms;

namespace Chemo.Test
{
    public class FluentIconsTest
    {
        [Fact]
        public void ItPicksTheFirstInstalledFont()
        {
            Assert.Equal("Segoe UI", FluentIcons.FindFont("Segoe UI", "Segoe MDL2 Assets"));
            Assert.Equal("Segoe MDL2 Assets", FluentIcons.FindFont("No Such Font", "Segoe MDL2 Assets"));
            Assert.Null(FluentIcons.FindFont("No Such Font", "Also No Such Font"));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ItCreatesStatusIconsWithDefaultFont(bool dark)
        {
            using ImageList icons = FluentIcons.CreateStatusIcons(16, dark);

            Assert.Equal(Enum.GetValues(typeof(TreatmentStatus)).Length, icons.Images.Count);
        }

        [Theory]
        [InlineData("Segoe MDL2 Assets", false)]
        [InlineData("Segoe MDL2 Assets", true)]
        [InlineData("No Such Font", false)]
        [InlineData("No Such Font", true)]
        [InlineData(null, false)]
        public void ItCreatesStatusIconsWithFallbacks(string? fontName, bool dark)
        {
            using ImageList icons = FluentIcons.CreateStatusIcons(16, dark, fontName);

            foreach (TreatmentStatus status in Enum.GetValues(typeof(TreatmentStatus)))
            {
                string key = status.ToString();
                Assert.True(icons.Images.ContainsKey(key), $"Missing icon for {key}");

                using Bitmap icon = new(icons.Images[key]!);
                Assert.Equal(new Size(16, 16), icon.Size);

                if (status == TreatmentStatus.NotStarted)
                {
                    Assert.False(HasVisiblePixels(icon));
                }
                else
                {
                    Assert.True(HasVisiblePixels(icon), $"Expected visible pixels for {key}");
                }
            }
        }

        [Theory]
        [InlineData(FluentIcons.CopyGlyph)]
        [InlineData(FluentIcons.OpenInNewWindowGlyph)]
        [InlineData(FluentIcons.CheckMarkGlyph)]
        public void ItDrawsMenuGlyphsWithMdl2Fallback(string glyph)
        {
            using Bitmap? icon = FluentIcons.DrawGlyph(glyph, 16, Color.White, "Segoe MDL2 Assets");

            Assert.NotNull(icon);
            Assert.Equal(new Size(16, 16), icon.Size);
            Assert.True(HasVisiblePixels(icon));
        }

        [Theory]
        [InlineData("No Such Font")]
        [InlineData(null)]
        public void ItReturnsNullGlyphWhenNoIconFontIsInstalled(string? fontName)
        {
            using Bitmap? icon = FluentIcons.DrawGlyph(FluentIcons.CopyGlyph, 16, Color.White, fontName);

            Assert.Null(icon);
        }

        private static bool HasVisiblePixels(Bitmap bitmap)
        {
            for (int y = 0; y < bitmap.Height; y++)
            {
                for (int x = 0; x < bitmap.Width; x++)
                {
                    if (bitmap.GetPixel(x, y).A > 0)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
