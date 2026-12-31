using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace App.Web.Pages;

/// <summary>
/// Displays the error page and logs request correlation data for unhandled failures.
/// </summary>
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
[IgnoreAntiforgeryToken]
public class Error : PageModel
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Error"/> class.
    /// </summary>
    /// <param name="logger">The logger supplied to the operation.</param>
    public Error(ILogger<Error> logger)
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
    public bool ShowRequestId => !string.IsNullOrEmpty(this.RequestId);

    /// <summary>
    /// Handles HTTP GET requests for this page model.
    /// </summary>
    public void OnGet()
    {
        this.RequestId = Activity.Current?.Id ?? this.HttpContext.TraceIdentifier;
        this.logger.LogError("Unhandled request error. RequestId: {RequestId}", this.RequestId);
    }

    private readonly ILogger<Error> logger;
}
