using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Html;

namespace App.Web.Logging;

/// <summary>
/// Cheap SQL coloring for the Logs page. Keywords, strings, comments,
/// bind parameters, and numbers only — no highlighter library.
/// </summary>
public static class SqlHighlight
{
    private static readonly Regex tokens = new(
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
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.IgnorePatternWhitespace | RegexOptions.Compiled);

    /// <summary>
    /// Formats the input value for display output.
    /// </summary>
    /// <param name="sql">The sql parameter.</param>
    /// <returns>The value produced by the operation.</returns>
    public static IHtmlContent Format(string? sql)
    {
        if (string.IsNullOrEmpty(sql))
        {
            return HtmlString.Empty;
        }

        StringBuilder builder = new(sql.Length + 64);
        int last = 0;

        foreach (Match match in tokens.Matches(sql))
        {
            if (match.Index > last)
            {
                builder.Append(WebUtility.HtmlEncode(sql[last..match.Index]));
            }

            string cssClass =
                match.Groups["comment"].Success ? "log-sql-comment" :
                match.Groups["string"].Success ? "log-sql-string" :
                match.Groups["param"].Success ? "log-sql-param" :
                match.Groups["number"].Success ? "log-sql-number" :
                "log-sql-keyword";

            builder
                .Append("<span class=\"")
                .Append(cssClass)
                .Append("\">")
                .Append(WebUtility.HtmlEncode(match.Value))
                .Append("</span>");

            last = match.Index + match.Length;
        }

        if (last < sql.Length)
        {
            builder.Append(WebUtility.HtmlEncode(sql[last..]));
        }

        return new HtmlString(builder.ToString());
    }
}
