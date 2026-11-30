using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using App.Application.Logging;

namespace App.Web.TagHelpers;

/// <summary>
/// Renders the log-level dropdown used by the Logs filter and the Control Panel.
/// The posted value is the Serilog level name. The closed control shows that level's pill.
/// </summary>
[HtmlTargetElement("log-level-picker", Attributes = "asp-for")]
public sealed class LogLevelPickerTagHelper : TagHelper
{
    private readonly IFileVersionProvider fileVersionProvider;
    private readonly IUrlHelperFactory urlHelperFactory;

    public LogLevelPickerTagHelper(IFileVersionProvider fileVersionProvider, IUrlHelperFactory urlHelperFactory)
    {
        this.fileVersionProvider = fileVersionProvider;
        this.urlHelperFactory = urlHelperFactory;
    }

    /// <summary>Model property that receives the chosen level name.</summary>
    [HtmlAttributeName("asp-for")]
    public ModelExpression For { get; set; } = null!;

    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    /// <summary>
    /// Replaces the tag with a dropdown of level pills. Radios carry the form field.
    /// </summary>
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        string name = ViewContext.ViewData.TemplateInfo.GetFullHtmlFieldName(For.Name);
        string id = TagBuilder.CreateSanitizedId(name, "_");
        string current = For.Model?.ToString() ?? "";

        string? selected = LogLevelBadge.Levels.FirstOrDefault(level =>
            level.Equals(current, StringComparison.OrdinalIgnoreCase));
        LogSeverity shown = Enum.TryParse(selected ?? current, ignoreCase: true, out LogSeverity parsed) && Enum.IsDefined(parsed)
            ? parsed
            : LogSeverity.Verbose;

        TagBuilder button = new("button");
        button.Attributes["type"] = "button";
        button.Attributes["id"] = id;
        button.AddCssClass("form-select log-level-picker text-start");
        button.Attributes["data-bs-toggle"] = "dropdown";
        button.Attributes["aria-expanded"] = "false";

        button.InnerHtml.AppendHtml(LogLevelBadge.Create(
            shown,
            ViewContext,
            urlHelperFactory,
            fileVersionProvider));

        if (ViewContext.ModelState.TryGetValue(name, out ModelStateEntry? state) && state.Errors.Count > 0)
        {
            button.AddCssClass("is-invalid");
        }

        TagBuilder menu = new("ul");
        menu.AddCssClass("dropdown-menu log-level-menu");

        foreach (string level in LogLevelBadge.Levels)
        {
            bool isSelected = level == selected;

            TagBuilder input = new("input");
            input.TagRenderMode = TagRenderMode.SelfClosing;
            input.Attributes["type"] = "radio";
            input.Attributes["name"] = name;
            input.Attributes["value"] = level;

            if (isSelected)
            {
                input.Attributes["checked"] = "checked";
            }

            TagBuilder label = new("label");
            label.AddCssClass("dropdown-item");
            label.Attributes["aria-current"] = isSelected ? "true" : "false";
            label.InnerHtml.AppendHtml(input);
            label.InnerHtml.AppendHtml(LogLevelBadge.Create(
                Enum.Parse<LogSeverity>(level),
                ViewContext,
                this.urlHelperFactory,
                this.fileVersionProvider));

            TagBuilder item = new("li");
            item.InnerHtml.AppendHtml(label);
            menu.InnerHtml.AppendHtml(item);
        }

        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", "dropdown");
        output.Content.AppendHtml(button);
        output.Content.AppendHtml(menu);
    }
}
