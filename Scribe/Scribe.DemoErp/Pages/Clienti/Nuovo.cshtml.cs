using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Scribe.DemoErp.Data;
using Scribe.DemoErp.Models;

namespace Scribe.DemoErp.Pages.Clienti;

public class NuovoClienteModel : PageModel
{
    private readonly DemoDataStore _store;
    public NuovoClienteModel(DemoDataStore store) => _store = store;

    [BindProperty] public Cliente Input { get; set; } = new();
    public bool Salvato { get; private set; }
    public string? NomeSalvato { get; private set; }
    public int IdSalvato { get; private set; }

    public void OnGet() { }

    public IActionResult OnPost()
    {
        if (string.IsNullOrWhiteSpace(Input.Nome) || string.IsNullOrWhiteSpace(Input.Cognome))
        {
            ModelState.AddModelError("Input.Nome", "Nome e Cognome sono obbligatori");
            return Page();
        }

        var saved  = _store.AddCliente(Input);
        Salvato    = true;
        NomeSalvato = saved.NomeCompleto;
        IdSalvato  = saved.Id;
        Input      = new(); // reset form
        return Page();
    }
}
