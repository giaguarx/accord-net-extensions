using Scribe.DemoErp.Models;

namespace Scribe.DemoErp.Data;

/// <summary>In-memory data store – perfect for demo purposes, no DB setup needed.</summary>
public class DemoDataStore
{
    private static int _clienteSeq = 10;
    private static int _ordineSeq  = 100;

    public List<Cliente> Clienti { get; } = new()
    {
        new Cliente { Id = 1, Nome = "Luca",   Cognome = "Bianchi",  Email = "luca.bianchi@email.it",   Telefono = "333-1111111", CodiceFiscale = "BNCLCU80A01H501X" },
        new Cliente { Id = 2, Nome = "Giulia", Cognome = "Ferrari",  Email = "giulia.ferrari@email.it", Telefono = "333-2222222", CodiceFiscale = "FRRGLI85B41H501Y" },
        new Cliente { Id = 3, Nome = "Marco",  Cognome = "Esposito", Email = "marco.esposito@email.it", Telefono = "333-3333333", CodiceFiscale = "SPSMRC78C01H501Z" },
    };

    public List<Ordine> Ordini { get; } = new()
    {
        new Ordine { Id = 1, NumeroOrdine = "ORD-0001", ClienteId = 1, ClienteNome = "Luca Bianchi",   DataOrdine = DateTime.Today.AddDays(-5), Articoli = "10x Prodotto Alpha", Importo = 1500.00m, Stato = "Confermato" },
        new Ordine { Id = 2, NumeroOrdine = "ORD-0002", ClienteId = 2, ClienteNome = "Giulia Ferrari", DataOrdine = DateTime.Today.AddDays(-2), Articoli = "5x Prodotto Beta",  Importo = 750.00m,  Stato = "In Lavorazione" },
    };

    public Cliente? FindCliente(int id) => Clienti.FirstOrDefault(c => c.Id == id);

    public List<Cliente> SearchClienti(string? q)
    {
        if (string.IsNullOrWhiteSpace(q)) return Clienti;
        q = q.ToLowerInvariant();
        return Clienti.Where(c =>
            c.Nome.ToLower().Contains(q) ||
            c.Cognome.ToLower().Contains(q) ||
            c.Email.ToLower().Contains(q) ||
            c.CodiceFiscale.ToLower().Contains(q)).ToList();
    }

    public Cliente AddCliente(Cliente c)
    {
        c.Id            = ++_clienteSeq;
        c.DataCreazione = DateTime.Now;
        Clienti.Add(c);
        return c;
    }

    public Ordine AddOrdine(Ordine o)
    {
        o.Id            = ++_ordineSeq;
        o.NumeroOrdine  = $"ORD-{o.Id:D4}";
        o.DataCreazione = DateTime.Now;
        var cliente = FindCliente(o.ClienteId);
        o.ClienteNome = cliente?.NomeCompleto ?? "Sconosciuto";
        Ordini.Add(o);
        return o;
    }
}
