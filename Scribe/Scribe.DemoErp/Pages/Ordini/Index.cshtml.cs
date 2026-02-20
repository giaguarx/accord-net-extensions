using Microsoft.AspNetCore.Mvc.RazorPages;
using Scribe.DemoErp.Data;
using Scribe.DemoErp.Models;

namespace Scribe.DemoErp.Pages.Ordini;

public class OrdiniIndexModel : PageModel
{
    private readonly DemoDataStore _store;
    public OrdiniIndexModel(DemoDataStore store) => _store = store;

    public List<Ordine> Ordini { get; private set; } = new();

    public void OnGet() =>
        Ordini = _store.Ordini.OrderByDescending(o => o.DataCreazione).ToList();
}
