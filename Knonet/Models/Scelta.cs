namespace Knonet.Models;

/// <summary>
/// Rappresenta una scelta del motore decisionale, con concetti a favore e contro.
/// </summary>
public class Scelta
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Titolo { get; set; } = string.Empty;
    public string Descrizione { get; set; } = string.Empty;
    public Guid AreaId { get; set; }
    public List<Guid> ConcettiAFavoreIds { get; set; } = new();
    public List<Guid> ConcettiControIds { get; set; } = new();
}
