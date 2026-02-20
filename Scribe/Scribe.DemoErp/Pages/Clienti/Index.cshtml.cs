using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Scribe.DemoErp.Data;
using Scribe.DemoErp.Models;

namespace Scribe.DemoErp.Pages.Clienti;

public class ClientiIndexModel : PageModel
{
    private readonly DemoDataStore _store;
    public ClientiIndexModel(DemoDataStore store) => _store = store;

    [BindProperty(SupportsGet = true)] public string? Ricerca { get; set; }
    public List<Cliente> Clienti { get; private set; } = new();

    public void OnGet() => Clienti = _store.SearchClienti(Ricerca);
}
