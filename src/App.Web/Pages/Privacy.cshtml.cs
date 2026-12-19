using Microsoft.AspNetCore.Mvc.RazorPages;

namespace App.Web.Pages;

/// <summary>
/// Serves the privacy page and provides a simple post action for exception logging verification.
/// </summary>
public class PrivacyModel : PageModel
{
    private readonly ILogger<PrivacyModel> logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="PrivacyModel"/> class.
    /// </summary>
    /// <param name="logger">The logger supplied to the operation.</param>
    public PrivacyModel(ILogger<PrivacyModel> logger)
    {
        this.logger = logger;
    }

    /// <summary>
    /// Handles HTTP GET requests for this page model.
    /// </summary>
    public void OnGet()
    {
    }

    /// <summary>
    /// Handles HTTP POST requests for this page model.
    /// </summary>
    public void OnPost()
    {
        try
        {
            throw new Exception("This is a test exception for demonstration purposes.");
        }
        catch (Exception e)
        {
            // log the exception here if needed
            this.logger.LogError(e, "An error occurred while processing the request.");
        }
    }
}
