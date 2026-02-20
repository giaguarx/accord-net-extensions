using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Scribe.DemoErp.Models;

namespace Scribe.DemoErp.Pages;

public class LoginPageModel : PageModel
{
    [BindProperty] public LoginModel Input { get; set; } = new();
    public string? ErrorMessage { get; set; }

    private const string ValidUser = "admin";
    private const string ValidPass = "demo1234";

    public IActionResult OnGet()
    {
        if (HttpContext.Session.GetString("user") == ValidUser)
            return RedirectToPage("/Index");
        return Page();
    }

    public IActionResult OnPost()
    {
        if (Input.Username == ValidUser && Input.Password == ValidPass)
        {
            HttpContext.Session.SetString("user", ValidUser);
            return RedirectToPage("/Index");
        }
        ErrorMessage = "Credenziali non valide. Riprova.";
        return Page();
    }

    public IActionResult OnGetLogout()
    {
        HttpContext.Session.Clear();
        return RedirectToPage("/Login");
    }
}
