using App.Application.Logging;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace App.Web.TagHelpers;

/// <summary>
/// Renders a log level as a colored pill with its icon to the left of the name.
/// </summary>
/// <param name="fileVersionProvider">The file version provider supplied to the operation.</param>
/// <param name="urlHelperFactory">The url helper factory supplied to the operation.</param>
[HtmlTargetElement("log-level-pill", Attributes = "level")]
public sealed class LogLevelPillTagHelper(
    IFileVersionProvider fileVersionProvider,
    IUrlHelperFactory urlHelperFactory) : TagHelper
{
    /// <summary>Gets or sets serilog severity, such as Information or Fatal. The markup attribute is still the level name.</summary>
    public LogSeverity Level { get; set; } = LogSeverity.Verbose;

    /// <summary>
    /// Gets or sets the view context.
    /// </summary>
    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    /// <summary>
    /// Replaces the tag with the level pill.
    /// </summary>
    /// <param name="context">The context supplied to the operation.</param>
    /// <param name="output">The output supplied to the operation.</param>
    public override void
        Process(
            TagHelperContext context,
            TagHelperOutput output)
    {
        output.TagName = null;
        output.Content.SetHtmlContent(LogLevelBadge.Create(this.Level, this.ViewContext, urlHelperFactory, fileVersionProvider));
    }
}
