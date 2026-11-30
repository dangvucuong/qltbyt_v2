using System.Text.RegularExpressions;
using iText.Html2pdf;
using iText.Layout.Font;

namespace QLTBYT.API.Helpers;

/// <summary>Đổi phiếu HTML hiện tại thành file PDF.</summary>
public static class HtmlSlipPdf
{
    private static readonly string[] FontFiles =
    {
        "times.ttf",
        "timesbd.ttf",
        "timesi.ttf",
        "timesbi.ttf",
    };

    public static byte[] Convert(string html)
    {
        var source = Regex.Replace(
            html,
            "<div class=\"toolbar\">.*?</div>",
            string.Empty,
            RegexOptions.Singleline | RegexOptions.IgnoreCase);

        using var output = new MemoryStream();
        var fonts = new FontProvider();
        fonts.AddStandardPdfFonts();
        var fontDir = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
        foreach (var file in FontFiles)
        {
            var path = Path.Combine(fontDir, file);
            if (File.Exists(path))
                fonts.AddFont(path);
        }

        var props = new ConverterProperties();
        props.SetFontProvider(fonts);
        props.SetCharset("utf-8");
        HtmlConverter.ConvertToPdf(source, output, props);
        return output.ToArray();
    }
}
