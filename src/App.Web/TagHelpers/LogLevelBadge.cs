using App.Application.Logging;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace App.Web.TagHelpers;

/// <summary>
/// Builds the colored log-level pill used by the pill tag and the level picker.
/// </summary>
internal static class LogLevelBadge
{
    /// <summary>
    /// Serilog level names, in severity order. The value stored by a form stays this name.
    /// </summary>
    public static readonly string[] Levels = Enum.GetNames<LogSeverity>();

    /// <summary>
    /// Creates the pill for a level, including its versioned icon.
    /// </summary>
    /// <returns>The result of create.</returns>
    /// <param name="level">The level supplied to the operation.</param>
    /// <param name="viewContext">The view context supplied to the operation.</param>
    /// <param name="urlHelperFactory">The url helper factory supplied to the operation.</param>
    /// <param name="fileVersionProvider">The file version provider supplied to the operation.</param>
    public static TagBuilder Create(
        LogSeverity level,
        ViewContext viewContext,
        IUrlHelperFactory urlHelperFactory,
        IFileVersionProvider fileVersionProvider)
    {
        string path = urlHelperFactory.GetUrlHelper(viewContext).Content($"~/images/{IconName(level)}.png");
        string versionedPath = fileVersionProvider.AddFileVersionToPath(viewContext.HttpContext.Request.PathBase, path);

        TagBuilder image = new("img")
        {
            TagRenderMode = TagRenderMode.SelfClosing,
            Attributes =
            {
                ["src"] = versionedPath,
                ["alt"] = "",
                ["width"] = "16",
                ["height"] = "16",
            },
        };

        TagBuilder badge = new("span");
        badge.AddCssClass($"badge log-level {BadgeClass(level)}");
        badge.InnerHtml.AppendHtml(image);
        badge.InnerHtml.Append(DisplayName(level));
        return badge;
    }

    /// <summary>
    /// Visible pill text. The level value itself stays the Serilog name.
    /// </summary>
    /// <returns>The result of display name.</returns>
    /// <param name="level">The level supplied to the operation.</param>
    public static string DisplayName(LogSeverity level) => level switch
    {
        LogSeverity.Information => "Info",
        _ => level.ToString(),
    };

    private static string BadgeClass(LogSeverity level) => $"log-level-{level.ToString().ToLowerInvariant()}";

    private static string IconName(LogSeverity level) => level.ToString().ToLowerInvariant();
}
