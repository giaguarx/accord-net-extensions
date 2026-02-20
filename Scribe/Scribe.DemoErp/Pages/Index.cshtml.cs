using Microsoft.AspNetCore.Mvc.RazorPages;
using Scribe.DemoErp.Data;
using Scribe.DemoErp.Models;

namespace Scribe.DemoErp.Pages;

public class IndexModel : PageModel
{
    private readonly DemoDataStore _store;
    public IndexModel(DemoDataStore store) => _store = store;

    public int TotaleClienti { get; private set; }
    public int TotaleOrdini { get; private set; }
    public int OrdiniInLavorazione { get; private set; }
    public decimal FatturatoTotale { get; private set; }
    public List<Ordine> UltimiOrdini { get; private set; } = new();

    public void OnGet()
    {
        TotaleClienti      = _store.Clienti.Count;
        TotaleOrdini       = _store.Ordini.Count;
        OrdiniInLavorazione = _store.Ordini.Count(o => o.Stato == "In Lavorazione");
        FatturatoTotale    = _store.Ordini.Sum(o => o.Importo);
        UltimiOrdini       = _store.Ordini.OrderByDescending(o => o.DataCreazione).Take(5).ToList();
    }
}
