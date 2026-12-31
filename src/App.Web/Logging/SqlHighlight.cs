using System.Text;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Html;

namespace App.Web.Logging;

/// <summary>
/// Cheap SQL coloring for the Logs page. Keywords, strings, comments,
/// bind parameters, and numbers only — no highlighter library.
/// Search matches from <see cref="SearchHighlight"/> are marked inside each fragment.
/// </summary>
public static partial class SqlHighlight
{
    /// <summary>
    /// Colors SQL tokens and wraps each occurrence of <paramref name="term"/> the same way
    /// <see cref="SearchHighlight.Format(string?, string?)"/> does.
    /// </summary>
    /// <param name="sql">
    /// The SQL text to display.
    /// </param>
    /// <param name="term">
    /// The log-page search term. A blank term leaves the SQL colored with no search marks.
    /// </param>
    /// <returns>
    /// Encoded HTML for the Logs page.
    /// </returns>
    public static IHtmlContent Format(string? sql, string? term = null)
    {
        if (string.IsNullOrEmpty(sql))
        {
            return HtmlString.Empty;
        }

        StringBuilder builder = new(sql.Length + 64);
        int last = 0;

        foreach (Match match in Tokens().Matches(sql))
        {
            if (match.Index > last)
            {
                AppendSearch(builder, sql[last..match.Index], term);
            }

#pragma warning disable S3358
            string cssClass =
                match.Groups["comment"].Success ? "log-sql-comment" :
                match.Groups["string"].Success ? "log-sql-string" :
                match.Groups["param"].Success ? "log-sql-param" :
                match.Groups["number"].Success ? "log-sql-number" :
                "log-sql-keyword";
#pragma warning restore S3358

            builder
                .Append("<span class=\"")
                .Append(cssClass)
                .Append("\">");

            AppendSearch(builder, match.Value, term);

            builder.Append("</span>");

            last = match.Index + match.Length;
        }

        if (last < sql.Length)
        {
            AppendSearch(builder, sql[last..], term);
        }

        return new HtmlString(builder.ToString());
    }

    [GeneratedRegex(
        """
        (?<comment>--[^\n]*|/\*[\s\S]*?\*/)
        |(?<string>'(?:''|[^'])*')
        |(?<param>[:@][A-Za-z_][A-Za-z0-9_]*)
        |(?<number>\b\d+(?:\.\d+)?\b)
        |(?<keyword>\b(?:
            SELECT|INSERT|UPDATE|DELETE|FROM|WHERE|AND|OR|NOT|NULL|IS|IN|LIKE|AS|SET|
            JOIN|INNER|LEFT|RIGHT|OUTER|ON|ORDER|BY|GROUP|HAVING|DESC|ASC|UNION|ALL|
            DISTINCT|INTO|VALUES|CASE|WHEN|THEN|ELSE|END|EXISTS|BETWEEN|UPPER|LOWER|
            NVL|COALESCE|CAST|COUNT|SUM|MIN|MAX|DUAL
        )\b)
        """,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex Tokens();

    /// <summary>
    /// Appends <paramref name="text"/> after <see cref="SearchHighlight"/> encoding and marking.
    /// </summary>
    /// <param name="builder">
    /// The HTML being built for the SQL fragment.
    /// </param>
    /// <param name="text">
    /// A token or gap from the SQL.
    /// </param>
    /// <param name="term">
    /// The log-page search term.
    /// </param>
    private static void AppendSearch(StringBuilder builder, string text, string? term)
    {
        using StringWriter writer = new();
        SearchHighlight.Format(text, term).WriteTo(writer, HtmlEncoder.Default);
        builder.Append(writer.ToString());
    }
}
