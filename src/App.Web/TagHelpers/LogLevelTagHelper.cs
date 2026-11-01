
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace App.Web.TagHelpers;

/// <summary>
/// Renders a log level as a colored pill with its icon to the left of the name.
/// </summary>
[HtmlTargetElement("log-level", Attributes = "level")]
public sealed class LogLevelTagHelper : TagHelper
{
    private readonly IFileVersionProvider _fileVersionProvider;
    private readonly IUrlHelperFactory _urlHelperFactory;

    public LogLevelTagHelper(IFileVersionProvider fileVersionProvider, IUrlHelperFactory urlHelperFactory)
    {
        _fileVersionProvider = fileVersionProvider;
        _urlHelperFactory = urlHelperFactory;
    }

    /// <summary>Serilog level name, such as Information or Fatal.</summary>
    public string Level { get; set; } = "";

    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    /// <summary>
    /// Replaces the tag with the level pill.
    /// </summary>
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "span";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", $"badge log-level {BadgeClass(Level)}");

        string path = _urlHelperFactory.GetUrlHelper(ViewContext).Content($"~/images/{IconName(Level)}.png");
        string versionedPath = _fileVersionProvider.AddFileVersionToPath(ViewContext.HttpContext.Request.PathBase, path);

        TagBuilder image = new("img");
        image.TagRenderMode = TagRenderMode.SelfClosing;
        image.Attributes["src"] = versionedPath;
        image.Attributes["alt"] = "";
        image.Attributes["width"] = "16";
        image.Attributes["height"] = "16";

        output.Content.AppendHtml(image);
        output.Content.Append(DisplayName(Level));
    }

    /// <summary>
    /// Visible pill text. The level value itself stays the Serilog name.
    /// </summary>
    private static string DisplayName(string level) => level switch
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
