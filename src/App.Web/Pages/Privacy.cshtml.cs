using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace App.Web.Pages;

public class PrivacyModel : PageModel
{
    private readonly ILogger<PrivacyModel> logger;

    public PrivacyModel(ILogger<PrivacyModel> logger)
    {
        this.logger = logger;
    }

    public void OnGet()
    {
        try
        {
            throw new InvalidOperationException("Temporary test exception for the Logs page.");
        }
        catch (Exception ex)
        {
            this.logger.LogError(ex, "Temporary test exception.");
        }
    }

    public void OnPost()
    {
        try
        {
            throw new Exception("This is a test exception for demonstration purposes.");
        }
        catch (Exception e)
        {
            //log the exception here if needed
            this.logger.LogError("An error occurred while processing the request." + e);
        }
    }
}
