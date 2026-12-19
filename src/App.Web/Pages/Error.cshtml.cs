using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace App.Web.Pages;

/// <summary>
/// Displays the error page and logs request correlation data for unhandled failures.
/// </summary>
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
[IgnoreAntiforgeryToken]
public class ErrorModel : PageModel
{
    private readonly ILogger<ErrorModel> logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ErrorModel"/> class.
    /// </summary>
    /// <param name="logger">The logger supplied to the operation.</param>
    public ErrorModel(ILogger<ErrorModel> logger)
    {
        this.logger = logger;
    }

    /// <summary>
    /// Gets or sets the request identifier used for correlation or filtering.
    /// </summary>
    public string? RequestId { get; set; }

    /// <summary>
    /// Gets a value indicating whether request id.
    /// </summary>
    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);

    /// <summary>
    /// Handles HTTP GET requests for this page model.
    /// </summary>
    public void OnGet()
    {
        RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
        this.logger.LogError("Unhandled request error. RequestId: {RequestId}", RequestId);
    }
}
