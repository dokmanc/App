using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace App.Web.Pages;

/// <summary>
/// Serves the test page.
/// </summary>
public class Test : PageModel
{

    [BindProperty]
    [Required(ErrorMessage = "Name is required")]
    [Display(Name = "Model Display Property Name")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the amount entered on the test page.
    /// </summary>
    [BindProperty]
    [Display(Name = "Amount")]
    public decimal? Amount { get; set; }

    /// <summary>
    /// Handles HTTP GET requests for this page model.
    /// </summary>
    public void OnGet()
    {
    }

    /// <summary>
    /// Handles HTTP POST requests for this page model.
    /// </summary>
    /// <returns>The posted name.</returns>
    public IActionResult OnPost()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        string postedName = this.Name;
        return Page();
    }
}
