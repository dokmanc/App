using App.Web.Logging;
using Microsoft.AspNetCore.Html;

namespace App.Tests.Logging;

public class SqlHighlightTests
{
    [Fact]
    public void Format_MarksASearchHitInsideAKeywordAndATableName()
    {
        IHtmlContent html = SqlHighlight.Format("SELECT name FROM Rates", "rates");

        Assert.Contains(
            "<span class=\"log-sql-keyword\">FROM</span> <mark class=\"log-search-hit\">Rates</mark>",
            ToHtml(html),
            StringComparison.Ordinal);
    }

    [Fact]
    public void Format_MarksASearchHitThatSitsInsideAKeyword()
    {
        IHtmlContent html = SqlHighlight.Format("SELECT name FROM Rates", "select");

        Assert.StartsWith(
            "<span class=\"log-sql-keyword\"><mark class=\"log-search-hit\">SELECT</mark></span>",
            ToHtml(html),
            StringComparison.Ordinal);
    }

    private static string ToHtml(IHtmlContent content)
    {
        using StringWriter writer = new();
        content.WriteTo(writer, System.Text.Encodings.Web.HtmlEncoder.Default);

        return writer.ToString();
    }
}
