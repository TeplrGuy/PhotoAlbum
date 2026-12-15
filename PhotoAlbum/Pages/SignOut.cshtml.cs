using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace PhotoAlbum.Pages;

/// <summary>
/// Signs the admin out of both the local authentication cookie and the
/// Microsoft Entra ID (OpenID Connect) session.
/// </summary>
public class SignOutModel : PageModel
{
    public IActionResult OnGet()
    {
        if (User.Identity is null || !User.Identity.IsAuthenticated)
        {
            return RedirectToPage("/Index");
        }

        return SignOut(
            new AuthenticationProperties { RedirectUri = "/" },
            CookieAuthenticationDefaults.AuthenticationScheme,
            OpenIdConnectDefaults.AuthenticationScheme);
    }
}
