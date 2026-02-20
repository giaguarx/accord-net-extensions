namespace Knonet.Models;

/// <summary>
/// Rappresenta un concetto atomico (nodo del grafo).
/// </summary>
public class Concetto
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Titolo { get; set; } = string.Empty;
    public string Descrizione { get; set; } = string.Empty;
    public TipologiaConcetto Tipologia { get; set; }
    public double? PesoCustom { get; set; }
    public DateTime DataCreazione { get; set; } = DateTime.Now;
    public List<string> Tags { get; set; } = new();
    public Guid AreaId { get; set; }
    public bool IsNativo { get; set; } = true;

    /// <summary>
    /// Restituisce il peso effettivo: custom se impostato, altrimenti il default della tipologia.
    /// </summary>
    public double PesoEffettivo => PesoCustom ?? Tipologia.PesoDefault();
}
