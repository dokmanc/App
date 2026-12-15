using Microsoft.AspNetCore.Razor.TagHelpers;

namespace App.Web.TagHelpers
{
    [HtmlTargetElement("alert")]
    public class AlertTagHelper : TagHelper
    {
        //public string? Message { get; set; }

        public AlertType Type { get; set; }

        public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
        {

            //TagHelperContent childContent = await output.GetChildContentAsync();
            //string message = childContent.GetContent();   // "Message"

            output.TagName = "div";
            output.TagMode = TagMode.StartTagAndEndTag;
            output.Attributes.Add("class", "alert alert-" + Type.ToString().ToLowerInvariant());
            output.Attributes.Add("role", "alert");    
            //output.Content.SetContent(output.Content.GetContent() ?? Message);    // Sets the content of the <div> tag 
        }
    }
}
