using Microsoft.AspNetCore.Razor.TagHelpers;

namespace App.Web.TagHelpers
{
    /// <summary>
    /// Renders an <c>alert</c> HTML element as an alert <c>div</c>.
    /// </summary>
    /// <remarks>Adds Bootstrap alert styling based on <see cref="AlertType"/> and sets the alert
    /// role.</remarks>
    [HtmlTargetElement("alert")]
    public class AlertTagHelper : TagHelper
    {
        // public string? Message { get; set; }

        /// <summary>
        /// Gets or sets the type.
        /// </summary>
        public AlertType Type { get; set; }

        /// <summary>
        /// Processes the tag helper and renders the alert <c>div</c> with the appropriate Bootstrap classes and role.
        /// </summary>
        /// <param name="context">The tag helper context.</param>
        /// <param name="output">The tag helper output.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
        {
            // TagHelperContent childContent = await output.GetChildContentAsync();
            // string message = childContent.GetContent();   // "Message"
            output.TagName = "div";
            output.TagMode = TagMode.StartTagAndEndTag;
            output.Attributes.Add("class", "alert alert-" + this.Type.ToString().ToLowerInvariant());
            output.Attributes.Add("role", "alert");

            // output.Content.SetContent(output.Content.GetContent() ?? Message);    // Sets the content of the <div> tag
        }
    }
}
