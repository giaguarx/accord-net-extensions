namespace Knonet.Models;

/// <summary>
/// Contenitore principale per tutti i dati dell'applicazione Knonet.
/// Usato per serializzazione/deserializzazione JSON.
/// </summary>
public class KnonetData
{
    public List<Area> Aree { get; set; } = new();
    public List<Concetto> Concetti { get; set; } = new();
    public List<Connessione> Connessioni { get; set; } = new();
    public List<VersionePesi> VersioniPesi { get; set; } = new();
    public List<Scelta> Scelte { get; set; } = new();
    public Guid? VersionePesiAttivaId { get; set; }
}

/// <summary>
/// Formato di esportazione per selezioni parziali (.knn).
/// </summary>
public class KnnExportData
{
    public List<Concetto> Concetti { get; set; } = new();
    public List<Connessione> ConnessioniInterne { get; set; } = new();
    public List<ConnessioneEsterna> ConnessioniEsterne { get; set; } = new();
}

/// <summary>
/// Rappresenta una connessione verso un nodo esterno alla selezione.
/// </summary>
public class ConnessioneEsterna
{
    public Connessione Connessione { get; set; } = null!;
    public Guid AreaEsternaId { get; set; }
    public string NomeAreaEsterna { get; set; } = string.Empty;
}
