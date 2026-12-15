using System.Net;
using System.Text;
using Microsoft.AspNetCore.Html;

namespace App.Web.Logging;

/// <summary>
/// Wraps each occurrence of a search term in HTML so the Logs page can mark matches.
/// </summary>
public static class SearchHighlight
{
    /// <summary>
    /// Encodes <paramref name="text"/> and wraps each case-insensitive occurrence of
    /// <paramref name="term"/> in a <c>mark</c> element.
    /// </summary>
    /// <param name="text">
    /// The displayed log text. A blank value produces empty HTML.
    /// </param>
    /// <param name="term">
    /// The search term from the log page. A blank term encodes <paramref name="text"/> with no marks.
    /// </param>
    /// <returns>
    /// Encoded HTML for the Logs page.
    /// </returns>
    public static IHtmlContent Format(string? text, string? term)
    {
        if (string.IsNullOrEmpty(text))
        {
            return HtmlString.Empty;
        }

        if (string.IsNullOrWhiteSpace(term))
        {
            return new HtmlString(WebUtility.HtmlEncode(text));
        }

        string needle = term.Trim();
        StringBuilder builder = new(text.Length + 32);
        int last = 0;

        while (true)
        {
            int found = text.IndexOf(needle, last, StringComparison.OrdinalIgnoreCase);

            if (found < 0)
            {
                break;
            }

            if (found > last)
            {
                builder.Append(WebUtility.HtmlEncode(text[last..found]));
            }

            builder
                .Append("<mark class=\"log-search-hit\">")
                .Append(WebUtility.HtmlEncode(text.Substring(found, needle.Length)))
                .Append("</mark>");

            last = found + needle.Length;
        }

        if (last < text.Length)
        {
            builder.Append(WebUtility.HtmlEncode(text[last..]));
        }

        return new HtmlString(builder.ToString());
    }
}
