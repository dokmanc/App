using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace App.Web.TagHelpers;

/// <summary>
/// Renders a log level as a colored pill with its icon to the left of the name.
/// </summary>
[HtmlTargetElement("log-level-pill", Attributes = "level")]
public sealed class LogLevelPillTagHelper : TagHelper
{
    private readonly IFileVersionProvider _fileVersionProvider;
    private readonly IUrlHelperFactory _urlHelperFactory;

    public LogLevelPillTagHelper(IFileVersionProvider fileVersionProvider, IUrlHelperFactory urlHelperFactory)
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
        output.TagName = null;
        output.Content.SetHtmlContent(LogLevelBadge.Create(Level, ViewContext, _urlHelperFactory, _fileVersionProvider));
    }
}
