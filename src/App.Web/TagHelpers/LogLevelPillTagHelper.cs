using App.Application.Logging;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;


namespace App.Web.TagHelpers;

/// <summary>
/// Renders a log level as a colored pill with its icon to the left of the name.
/// </summary>
[HtmlTargetElement("log-level-pill", Attributes = "level")]
public sealed class LogLevelPillTagHelper(
    IFileVersionProvider fileVersionProvider,
    IUrlHelperFactory urlHelperFactory) : TagHelper
{
    /// <summary>Serilog severity, such as Information or Fatal. The markup attribute is still the level name.</summary>
    public LogSeverity Level { get; set; } = LogSeverity.Verbose;

    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    /// <summary>
    /// Replaces the tag with the level pill.
    /// </summary>
    public override void
        Process(
            TagHelperContext context,
            TagHelperOutput output)
    {
        output.TagName = null;
        output.Content.SetHtmlContent(LogLevelBadge.Create(this.Level, this.ViewContext, urlHelperFactory, fileVersionProvider));
    }
}
