namespace Knonet.Models;

/// <summary>
/// Tipologia di un concetto atomico, con peso epistemico di default.
/// </summary>
public enum TipologiaConcetto
{
    FattoCerto,        // 1.0
    FattoProbabile,    // 0.8
    Testimonianza,     // 0.6
    TeoriaScientifica, // 0.75
    Deduzione,         // 0.85
    Induzione,         // 0.65
    Ipotesi,           // 0.4
    Opinione,          // 0.3
    Sillogismo         // 0.9
}

/// <summary>
/// Tipologia di connessione tra due concetti.
/// </summary>
public enum TipologiaConnessione
{
    DipendeDa,     // A dipende da B per essere vero
    Supporta,      // A fornisce supporto a B
    Contraddice,   // A contraddice B (bidirezionale)
    Precede,       // A precede logicamente o temporalmente B
    Equivale,      // A e B esprimono lo stesso concetto (bidirezionale)
    Esemplifica    // A è un esempio di B
}

/// <summary>
/// Tipo di area nella gerarchia.
/// </summary>
public enum TipoArea
{
    Contenitore, // può contenere altre aree, NON può contenere concetti
    Foglia       // può contenere concetti, NON può contenere sotto-aree
}

/// <summary>
/// Livello di accesso/visibilità di un'area.
/// </summary>
public enum LivelloAccesso
{
    Pubblico,  // visibile a tutti
    Condiviso, // visibile alle aree sorelle
    Privato    // visibile solo a questa area e alle sue figlie
}

/// <summary>
/// Metodi di estensione per le tipologie.
/// </summary>
public static class TipologiaEstensioni
{
    /// <summary>
    /// Restituisce il peso epistemico di default per la tipologia.
    /// </summary>
    public static double PesoDefault(this TipologiaConcetto tipologia) => tipologia switch
    {
        TipologiaConcetto.FattoCerto => 1.0,
        TipologiaConcetto.FattoProbabile => 0.8,
        TipologiaConcetto.Testimonianza => 0.6,
        TipologiaConcetto.TeoriaScientifica => 0.75,
        TipologiaConcetto.Deduzione => 0.85,
        TipologiaConcetto.Induzione => 0.65,
        TipologiaConcetto.Ipotesi => 0.4,
        TipologiaConcetto.Opinione => 0.3,
        TipologiaConcetto.Sillogismo => 0.9,
        _ => 0.5
    };

    /// <summary>
    /// Restituisce il colore associato alla tipologia del concetto (per il grafo).
    /// </summary>
    public static string Colore(this TipologiaConcetto tipologia) => tipologia switch
    {
        TipologiaConcetto.FattoCerto => "#2E7D32",        // verde scuro
        TipologiaConcetto.FattoProbabile => "#43A047",     // verde
        TipologiaConcetto.Testimonianza => "#FF8F00",      // ambra
        TipologiaConcetto.TeoriaScientifica => "#1565C0",  // blu
        TipologiaConcetto.Deduzione => "#6A1B9A",          // viola
        TipologiaConcetto.Induzione => "#8E24AA",          // viola chiaro
        TipologiaConcetto.Ipotesi => "#EF6C00",            // arancione
        TipologiaConcetto.Opinione => "#E53935",           // rosso
        TipologiaConcetto.Sillogismo => "#00838F",         // teal
        _ => "#757575"                                      // grigio
    };

    /// <summary>
    /// Restituisce l'etichetta italiana leggibile per la tipologia connessione.
    /// </summary>
    public static string Etichetta(this TipologiaConnessione tipologia) => tipologia switch
    {
        TipologiaConnessione.DipendeDa => "Dipende da",
        TipologiaConnessione.Supporta => "Supporta",
        TipologiaConnessione.Contraddice => "Contraddice",
        TipologiaConnessione.Precede => "Precede",
        TipologiaConnessione.Equivale => "Equivale",
        TipologiaConnessione.Esemplifica => "Esemplifica",
        _ => tipologia.ToString()
    };

    /// <summary>
    /// Indica se la tipologia di connessione è intrinsecamente bidirezionale.
    /// </summary>
    public static bool IsSempreBidirezionale(this TipologiaConnessione tipologia) =>
        tipologia is TipologiaConnessione.Contraddice or TipologiaConnessione.Equivale;

    /// <summary>
    /// Restituisce l'etichetta italiana per il livello di accesso.
    /// </summary>
    public static string Etichetta(this LivelloAccesso accesso) => accesso switch
    {
        LivelloAccesso.Pubblico => "Pubblico",
        LivelloAccesso.Condiviso => "Condiviso",
        LivelloAccesso.Privato => "Privato",
        _ => accesso.ToString()
    };
}
