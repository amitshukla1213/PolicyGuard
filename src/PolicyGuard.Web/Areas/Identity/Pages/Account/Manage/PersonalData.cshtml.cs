using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace PolicyGuard.Web.Areas.Identity.Pages.Account.Manage;

[Authorize]
public sealed class PersonalDataModel : PageModel
{
    public IActionResult OnGet() => NotFound();
}
