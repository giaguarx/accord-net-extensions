namespace Knonet.Models;

/// <summary>
/// Rappresenta una versione personalizzata dei pesi epistemici per le tipologie di concetto.
/// </summary>
public class VersionePesi
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Nome { get; set; } = string.Empty;
    public string Descrizione { get; set; } = string.Empty;
    public Dictionary<TipologiaConcetto, double> Pesi { get; set; } = new();

    /// <summary>
    /// Crea una versione pesi con i valori di default per tutte le tipologie.
    /// </summary>
    public static VersionePesi CreaDefault(string nome, string descrizione)
    {
        var versione = new VersionePesi
        {
            Nome = nome,
            Descrizione = descrizione
        };
        foreach (TipologiaConcetto tipo in Enum.GetValues<TipologiaConcetto>())
        {
            versione.Pesi[tipo] = tipo.PesoDefault();
        }
        return versione;
    }
}
