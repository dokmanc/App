using App.Application.Logging;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace App.Web.TagHelpers;

/// <summary>
/// Renders the log-level dropdown used by the Logs filter and the Control Panel.
/// The posted value is the Serilog level name. The closed control shows that level's pill.
/// </summary>
/// <param name="fileVersionProvider">The file version provider supplied to the operation.</param>
/// <param name="urlHelperFactory">The url helper factory supplied to the operation.</param>
[HtmlTargetElement("log-level-picker", Attributes = "asp-for")]
public sealed class LogLevelPickerTagHelper(
    IFileVersionProvider fileVersionProvider,
    IUrlHelperFactory urlHelperFactory)
    : TagHelper
{
    /// <summary>Gets or sets model property that receives the chosen level name.</summary>
    [HtmlAttributeName("asp-for")]
    public ModelExpression For { get; set; } = null!;

    /// <summary>
    /// Gets or sets the view context.
    /// </summary>
    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    /// <summary>
    /// Replaces the tag with a dropdown of level pills. Radios carry the form field.
    /// </summary>
    /// <param name="context">The context supplied to the operation.</param>
    /// <param name="output">The output supplied to the operation.</param>
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        string name = this.ViewContext.ViewData.TemplateInfo.GetFullHtmlFieldName(this.For.Name);
        string id = TagBuilder.CreateSanitizedId(name, "_");
        string current = this.For.Model?.ToString() ?? "";

        string? selected = LogLevelBadge.Levels.FirstOrDefault(level =>
            level.Equals(current, StringComparison.OrdinalIgnoreCase));
        LogSeverity shown = Enum.TryParse(selected ?? current, ignoreCase: true, out LogSeverity parsed) && Enum.IsDefined(parsed)
            ? parsed
            : LogSeverity.Verbose;

        TagBuilder button = new("button")
        {
            Attributes =
            {
                ["type"] = "button",
                ["id"] = id,
            },
        };

        button.AddCssClass("form-select log-level-picker text-start");
        button.Attributes["data-bs-toggle"] = "dropdown";
        button.Attributes["aria-expanded"] = "false";

        button.InnerHtml.AppendHtml(LogLevelBadge.Create(
            shown,
            this.ViewContext,
            urlHelperFactory,
            fileVersionProvider));

        if (this.ViewContext.ModelState.TryGetValue(name, out ModelStateEntry? state) && state.Errors.Count > 0)
        {
            button.AddCssClass("is-invalid");
        }

        TagBuilder menu = new("ul");
        menu.AddCssClass("dropdown-menu log-level-menu");

        foreach (string level in LogLevelBadge.Levels)
        {
            bool isSelected = level == selected;

            TagBuilder input = new("input")
            {
                TagRenderMode = TagRenderMode.SelfClosing,
                Attributes =
                {
                    ["type"] = "radio",
                    ["name"] = name,
                    ["value"] = level,
                },
            };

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
                this.ViewContext,
                urlHelperFactory,
                fileVersionProvider));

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
