namespace Knonet.Models;

/// <summary>
/// Rappresenta una connessione (arco del grafo) tra due concetti.
/// </summary>
public class Connessione
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ConcettoSorgenteId { get; set; }
    public Guid ConcettoDestinazioneId { get; set; }
    public TipologiaConnessione Tipologia { get; set; }
    public bool IsBidirezionale { get; set; }
    public double Peso { get; set; } = 1.0;
    public string Nota { get; set; } = string.Empty;
}
