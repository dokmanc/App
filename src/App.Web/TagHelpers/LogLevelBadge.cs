using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using App.Application.Logging;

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
    public static TagBuilder Create(
        string level,
        ViewContext viewContext,
        IUrlHelperFactory urlHelperFactory,
        IFileVersionProvider fileVersionProvider)
    {
        string path = urlHelperFactory.GetUrlHelper(viewContext).Content($"~/images/{IconName(level)}.png");
        string versionedPath = fileVersionProvider.AddFileVersionToPath(viewContext.HttpContext.Request.PathBase, path);

        TagBuilder image = new("img");
        image.TagRenderMode = TagRenderMode.SelfClosing;
        image.Attributes["src"] = versionedPath;
        image.Attributes["alt"] = "";
        image.Attributes["width"] = "16";
        image.Attributes["height"] = "16";

        TagBuilder badge = new("span");
        badge.AddCssClass($"badge log-level {BadgeClass(level)}");
        badge.InnerHtml.AppendHtml(image);
        badge.InnerHtml.Append(DisplayName(level));
        return badge;
    }

    /// <summary>
    /// Visible pill text. The level value itself stays the Serilog name.
    /// </summary>
    public static string DisplayName(string level) => level switch
    {
        "Information" => "Info",
        _ => level
    };

    private static string BadgeClass(string level) => level switch
    {
        "Verbose" => "log-level-verbose",
        "Debug" => "log-level-debug",
        "Information" => "log-level-information",
        "Warning" => "log-level-warning",
        "Error" => "log-level-error",
        "Fatal" => "log-level-fatal",
        _ => "log-level-verbose"
    };

    private static string IconName(string level) => level switch
    {
        "Verbose" or "Debug" or "Information" or "Warning" or "Error" or "Fatal" => level.ToLowerInvariant(),
        _ => "verbose"
    };
}
