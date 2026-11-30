using Microsoft.AspNetCore.Mvc.TagHelpers;
using Microsoft.AspNetCore.Razor.Runtime.TagHelpers;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace App.Web.TagHelpers
{
    [HtmlTargetElement("alert")]
    public class AlertTagHelper : TagHelper
    {
        public string? Message { get; set; }

        public enum AlertType
        {
            Info = 0,
            Success = 1,
            Warning = 2,
            Error = 3,
            Danger = 4,

            Primary = 5,
            Secondary = 6,
            Light = 7,
            Dark = 8
        }

        public AlertType Type { get; set; }

        public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
        {
            
            var childContent = await output.GetChildContentAsync();
            string message = childContent.GetContent();   // "Message"

            output.TagName = "div";
            output.TagMode = TagMode.StartTagAndEndTag;
            output.Attributes.Add("class", "alert alert-" + Type.ToString().ToLowerInvariant());
            output.Attributes.Add("role", "alert");    
            //output.Content.SetContent(output.Content.GetContent() ?? Message);    // Sets the content of the <div> tag 
        }
    }
}
