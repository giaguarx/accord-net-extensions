namespace Knonet.Models;

/// <summary>
/// Rappresenta un'area nella gerarchia. Può essere Contenitore (contiene sotto-aree)
/// o Foglia (contiene concetti).
/// </summary>
public class Area
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Nome { get; set; } = string.Empty;
    public string Descrizione { get; set; } = string.Empty;
    public TipoArea Tipo { get; set; }
    public Guid? AreaParenteId { get; set; }
    public List<Guid> SottoAreeIds { get; set; } = new();
    public List<Guid> ConcettiIds { get; set; } = new();
    public LivelloAccesso Accesso { get; set; } = LivelloAccesso.Pubblico;
    public string Colore { get; set; } = "#6c757d";
}
