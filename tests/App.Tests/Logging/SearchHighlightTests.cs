using App.Web.Logging;
using Microsoft.AspNetCore.Html;

namespace App.Tests.Logging;

public class SearchHighlightTests
{
    [Fact]
    public void Format_EncodesWhenTheTermIsBlank()
    {
        IHtmlContent html = SearchHighlight.Format("<ready>", "  ");

        Assert.Equal("&lt;ready&gt;", ToHtml(html));
    }

    [Fact]
    public void Format_MarksEachOccurrenceWithoutChangingCase()
    {
        IHtmlContent html = SearchHighlight.Format("Updating the rate then updating again", "updating");

        Assert.Equal(
            "<mark class=\"log-search-hit\">Updating</mark> the rate then <mark class=\"log-search-hit\">updating</mark> again",
            ToHtml(html));
    }

    [Fact]
    public void Format_EncodesMarkupInsideAMatch()
    {
        IHtmlContent html = SearchHighlight.Format("a <b> tag", "<b>");

        Assert.Equal("a <mark class=\"log-search-hit\">&lt;b&gt;</mark> tag", ToHtml(html));
    }

    private static string ToHtml(IHtmlContent content)
    {
        using StringWriter writer = new();
        content.WriteTo(writer, System.Text.Encodings.Web.HtmlEncoder.Default);

        return writer.ToString();
    }
}
