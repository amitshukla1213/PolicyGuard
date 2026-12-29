using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PolicyGuard.Infrastructure.Identity;

namespace PolicyGuard.Web.Areas.Identity.Pages.Account;

public sealed class LogoutModel(
    SignInManager<ApplicationUser> signInManager,
    ILogger<LogoutModel> logger) : PageModel
{
    public async Task<IActionResult> OnGetAsync()
    {
        return await SignOutAsync();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        return await SignOutAsync();
    }

    private async Task<IActionResult> SignOutAsync()
    {
        await signInManager.SignOutAsync();
        logger.LogInformation("User signed out.");
        return LocalRedirect(Url.Content("~/")!);
    }
}
