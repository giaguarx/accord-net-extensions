using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Scribe.DemoErp.Data;
using Scribe.DemoErp.Models;

namespace Scribe.DemoErp.Pages.Ordini;

public class NuovoOrdineModel : PageModel
{
    private readonly DemoDataStore _store;
    public NuovoOrdineModel(DemoDataStore store) => _store = store;

    [BindProperty] public Ordine Input { get; set; } = new();
    public List<Cliente> ClientiDisponibili { get; private set; } = new();
    public bool Salvato { get; private set; }
    public string? NumeroOrdine { get; private set; }
    public string? ClienteNome { get; private set; }

    public void OnGet()
    {
        Input.DataOrdine = DateTime.Today;
        ClientiDisponibili = _store.Clienti;
    }

    public IActionResult OnPost()
    {
        ClientiDisponibili = _store.Clienti;

        if (Input.ClienteId == 0 || string.IsNullOrWhiteSpace(Input.Articoli))
        {
            ModelState.AddModelError(string.Empty, "Cliente e articoli sono obbligatori");
            return Page();
        }

        var saved     = _store.AddOrdine(Input);
        Salvato       = true;
        NumeroOrdine  = saved.NumeroOrdine;
        ClienteNome   = saved.ClienteNome;
        Input         = new() { DataOrdine = DateTime.Today };
        return Page();
    }
}
