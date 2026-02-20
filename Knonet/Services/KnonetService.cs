using System.Text.Json;
using Knonet.Models;

namespace Knonet.Services;

/// <summary>
/// Servizio principale per la gestione dello stato in memoria di Knonet.
/// Mantiene aree, concetti, connessioni, versioni pesi e scelte.
/// </summary>
public class KnonetService
{
    private readonly List<Area> _aree = new();
    private readonly List<Concetto> _concetti = new();
    private readonly List<Connessione> _connessioni = new();
    private readonly List<VersionePesi> _versioniPesi = new();
    private readonly List<Scelta> _scelte = new();
    private Guid? _versionePesiAttivaId;

    // Evento per notificare i cambiamenti di stato
    public event Action? OnChange;

    public KnonetService()
    {
        PopolaDatiEsempio();
    }

    private void NotificaCambiamento() => OnChange?.Invoke();

    // ==================== AREE ====================

    public IReadOnlyList<Area> Aree => _aree.AsReadOnly();

    public Area? GetArea(Guid id) => _aree.FirstOrDefault(a => a.Id == id);

    public Area? GetAreaRadice() => _aree.FirstOrDefault(a => a.AreaParenteId == null);

    public List<Area> GetSottoAree(Guid areaId)
    {
        var area = GetArea(areaId);
        if (area == null) return new();
        return _aree.Where(a => area.SottoAreeIds.Contains(a.Id)).ToList();
    }

    /// <summary>
    /// Restituisce il percorso gerarchico dalla radice all'area specificata.
    /// </summary>
    public List<Area> GetPercorsoArea(Guid areaId)
    {
        var percorso = new List<Area>();
        var corrente = GetArea(areaId);
        while (corrente != null)
        {
            percorso.Insert(0, corrente);
            corrente = corrente.AreaParenteId.HasValue ? GetArea(corrente.AreaParenteId.Value) : null;
        }
        return percorso;
    }

    /// <summary>
    /// Restituisce tutte le aree foglia discendenti di un'area contenitore.
    /// </summary>
    public List<Area> GetAreeFogliaDiscendenti(Guid areaId)
    {
        var risultato = new List<Area>();
        var area = GetArea(areaId);
        if (area == null) return risultato;

        if (area.Tipo == TipoArea.Foglia)
        {
            risultato.Add(area);
            return risultato;
        }

        foreach (var sottoAreaId in area.SottoAreeIds)
        {
            risultato.AddRange(GetAreeFogliaDiscendenti(sottoAreaId));
        }
        return risultato;
    }

    // ==================== CONCETTI ====================

    public IReadOnlyList<Concetto> Concetti => _concetti.AsReadOnly();

    public Concetto? GetConcetto(Guid id) => _concetti.FirstOrDefault(c => c.Id == id);

    /// <summary>
    /// Restituisce i concetti di un'area foglia (nativi e ospiti).
    /// </summary>
    public List<Concetto> GetConcettiArea(Guid areaId)
    {
        var area = GetArea(areaId);
        if (area == null || area.Tipo != TipoArea.Foglia) return new();
        return _concetti.Where(c => area.ConcettiIds.Contains(c.Id)).ToList();
    }

    public void AggiungiConcetto(Concetto concetto)
    {
        _concetti.Add(concetto);
        var area = GetArea(concetto.AreaId);
        if (area != null && !area.ConcettiIds.Contains(concetto.Id))
        {
            area.ConcettiIds.Add(concetto.Id);
        }
        NotificaCambiamento();
    }

    public void AggiornaConcetto(Concetto concetto)
    {
        var index = _concetti.FindIndex(c => c.Id == concetto.Id);
        if (index >= 0)
        {
            _concetti[index] = concetto;
            NotificaCambiamento();
        }
    }

    public void EliminaConcetto(Guid id)
    {
        var concetto = GetConcetto(id);
        if (concetto == null) return;

        // Rimuovi dalle aree
        foreach (var area in _aree.Where(a => a.ConcettiIds.Contains(id)))
        {
            area.ConcettiIds.Remove(id);
        }

        // Rimuovi connessioni collegate
        _connessioni.RemoveAll(c => c.ConcettoSorgenteId == id || c.ConcettoDestinazioneId == id);

        // Rimuovi dalle scelte
        foreach (var scelta in _scelte)
        {
            scelta.ConcettiAFavoreIds.Remove(id);
            scelta.ConcettiControIds.Remove(id);
        }

        _concetti.Remove(concetto);
        NotificaCambiamento();
    }

    // ==================== CONNESSIONI ====================

    public IReadOnlyList<Connessione> Connessioni => _connessioni.AsReadOnly();

    public Connessione? GetConnessione(Guid id) => _connessioni.FirstOrDefault(c => c.Id == id);

    /// <summary>
    /// Restituisce tutte le connessioni che coinvolgono almeno uno dei concetti specificati.
    /// </summary>
    public List<Connessione> GetConnessioniPerConcetti(IEnumerable<Guid> concettiIds)
    {
        var ids = concettiIds.ToHashSet();
        return _connessioni.Where(c => ids.Contains(c.ConcettoSorgenteId) || ids.Contains(c.ConcettoDestinazioneId)).ToList();
    }

    /// <summary>
    /// Restituisce le connessioni in cui entrambi i nodi appartengono al set specificato.
    /// </summary>
    public List<Connessione> GetConnessioniInterne(IEnumerable<Guid> concettiIds)
    {
        var ids = concettiIds.ToHashSet();
        return _connessioni.Where(c => ids.Contains(c.ConcettoSorgenteId) && ids.Contains(c.ConcettoDestinazioneId)).ToList();
    }

    /// <summary>
    /// Restituisce le connessioni in cui solo un nodo appartiene al set (connessioni verso altre aree).
    /// </summary>
    public List<Connessione> GetConnessioniEsterne(IEnumerable<Guid> concettiIds)
    {
        var ids = concettiIds.ToHashSet();
        return _connessioni.Where(c =>
            (ids.Contains(c.ConcettoSorgenteId) && !ids.Contains(c.ConcettoDestinazioneId)) ||
            (!ids.Contains(c.ConcettoSorgenteId) && ids.Contains(c.ConcettoDestinazioneId))
        ).ToList();
    }

    /// <summary>
    /// Conta il numero di aree esterne collegate a un concetto.
    /// </summary>
    public int ContaAreeEsterneCollegate(Guid concettoId, Guid areaCorrenteId)
    {
        var concettiArea = GetConcettiArea(areaCorrenteId).Select(c => c.Id).ToHashSet();
        var connessioniEsterne = _connessioni.Where(c =>
            (c.ConcettoSorgenteId == concettoId && !concettiArea.Contains(c.ConcettoDestinazioneId)) ||
            (c.ConcettoDestinazioneId == concettoId && !concettiArea.Contains(c.ConcettoSorgenteId))
        );

        var areeEsterne = new HashSet<Guid>();
        foreach (var conn in connessioniEsterne)
        {
            var altroId = conn.ConcettoSorgenteId == concettoId ? conn.ConcettoDestinazioneId : conn.ConcettoSorgenteId;
            var altroConcetto = GetConcetto(altroId);
            if (altroConcetto != null)
            {
                areeEsterne.Add(altroConcetto.AreaId);
            }
        }
        return areeEsterne.Count;
    }

    /// <summary>
    /// Restituisce le aree esterne collegate a un concetto, raggruppate.
    /// </summary>
    public Dictionary<Area, List<Concetto>> GetAreeEsterneCollegate(Guid concettoId, Guid areaCorrenteId)
    {
        var concettiArea = GetConcettiArea(areaCorrenteId).Select(c => c.Id).ToHashSet();
        var risultato = new Dictionary<Area, List<Concetto>>();

        var connessioniEsterne = _connessioni.Where(c =>
            (c.ConcettoSorgenteId == concettoId && !concettiArea.Contains(c.ConcettoDestinazioneId)) ||
            (c.ConcettoDestinazioneId == concettoId && !concettiArea.Contains(c.ConcettoSorgenteId))
        );

        foreach (var conn in connessioniEsterne)
        {
            var altroId = conn.ConcettoSorgenteId == concettoId ? conn.ConcettoDestinazioneId : conn.ConcettoSorgenteId;
            var altroConcetto = GetConcetto(altroId);
            if (altroConcetto == null) continue;

            var area = GetArea(altroConcetto.AreaId);
            if (area == null) continue;

            if (!risultato.ContainsKey(area))
                risultato[area] = new();
            risultato[area].Add(altroConcetto);
        }

        return risultato;
    }

    public void AggiungiConnessione(Connessione connessione)
    {
        // Forza bidirezionalità per tipologie specifiche
        if (connessione.Tipologia.IsSempreBidirezionale())
            connessione.IsBidirezionale = true;

        _connessioni.Add(connessione);
        NotificaCambiamento();
    }

    public void AggiornaConnessione(Connessione connessione)
    {
        if (connessione.Tipologia.IsSempreBidirezionale())
            connessione.IsBidirezionale = true;

        var index = _connessioni.FindIndex(c => c.Id == connessione.Id);
        if (index >= 0)
        {
            _connessioni[index] = connessione;
            NotificaCambiamento();
        }
    }

    public void EliminaConnessione(Guid id)
    {
        _connessioni.RemoveAll(c => c.Id == id);
        NotificaCambiamento();
    }

    // ==================== VERSIONI PESI ====================

    public IReadOnlyList<VersionePesi> VersioniPesi => _versioniPesi.AsReadOnly();
    public Guid? VersionePesiAttivaId => _versionePesiAttivaId;

    public VersionePesi? GetVersionePesiAttiva() =>
        _versionePesiAttivaId.HasValue ? _versioniPesi.FirstOrDefault(v => v.Id == _versionePesiAttivaId.Value) : null;

    /// <summary>
    /// Restituisce il peso effettivo per una tipologia, considerando la versione pesi attiva.
    /// </summary>
    public double GetPesoPerTipologia(TipologiaConcetto tipologia)
    {
        var versione = GetVersionePesiAttiva();
        if (versione != null && versione.Pesi.TryGetValue(tipologia, out var peso))
            return peso;
        return tipologia.PesoDefault();
    }

    public void AggiungiVersionePesi(VersionePesi versione)
    {
        _versioniPesi.Add(versione);
        NotificaCambiamento();
    }

    public void AggiornaVersionePesi(VersionePesi versione)
    {
        var index = _versioniPesi.FindIndex(v => v.Id == versione.Id);
        if (index >= 0)
        {
            _versioniPesi[index] = versione;
            NotificaCambiamento();
        }
    }

    public void AttivaVersionePesi(Guid id)
    {
        _versionePesiAttivaId = id;
        NotificaCambiamento();
    }

    // ==================== SCELTE ====================

    public IReadOnlyList<Scelta> Scelte => _scelte.AsReadOnly();

    public List<Scelta> GetScelteArea(Guid areaId) =>
        _scelte.Where(s => s.AreaId == areaId).ToList();

    /// <summary>
    /// Calcola lo score di certezza per una scelta.
    /// SCORE = (somma pesi concetti a favore) - (somma pesi concetti contro)
    /// dove peso concetto = (PesoCustom ?? PesoDefault(Tipologia)) * Peso(Connessione)
    /// </summary>
    public double CalcolaScoreScelta(Scelta scelta)
    {
        double scoreFavore = 0;
        foreach (var id in scelta.ConcettiAFavoreIds)
        {
            var concetto = GetConcetto(id);
            if (concetto == null) continue;
            var pesoBase = concetto.PesoCustom ?? GetPesoPerTipologia(concetto.Tipologia);
            // Cerca connessione verso questo concetto
            var conn = _connessioni.FirstOrDefault(c =>
                (c.ConcettoSorgenteId == id || c.ConcettoDestinazioneId == id) &&
                (c.ConcettoSorgenteId == scelta.Id || c.ConcettoDestinazioneId == scelta.Id));
            var pesoConn = conn?.Peso ?? 1.0;
            scoreFavore += pesoBase * pesoConn;
        }

        double scoreContro = 0;
        foreach (var id in scelta.ConcettiControIds)
        {
            var concetto = GetConcetto(id);
            if (concetto == null) continue;
            var pesoBase = concetto.PesoCustom ?? GetPesoPerTipologia(concetto.Tipologia);
            var conn = _connessioni.FirstOrDefault(c =>
                (c.ConcettoSorgenteId == id || c.ConcettoDestinazioneId == id) &&
                (c.ConcettoSorgenteId == scelta.Id || c.ConcettoDestinazioneId == scelta.Id));
            var pesoConn = conn?.Peso ?? 1.0;
            scoreContro += pesoBase * pesoConn;
        }

        return scoreFavore - scoreContro;
    }

    public void AggiungiScelta(Scelta scelta)
    {
        _scelte.Add(scelta);
        NotificaCambiamento();
    }

    public void AggiornaScelta(Scelta scelta)
    {
        var index = _scelte.FindIndex(s => s.Id == scelta.Id);
        if (index >= 0)
        {
            _scelte[index] = scelta;
            NotificaCambiamento();
        }
    }

    // ==================== EXPORT / IMPORT ====================

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    /// <summary>
    /// Esporta tutti i dati in formato JSON.
    /// </summary>
    public string EsportaJson()
    {
        var data = new KnonetData
        {
            Aree = _aree.ToList(),
            Concetti = _concetti.ToList(),
            Connessioni = _connessioni.ToList(),
            VersioniPesi = _versioniPesi.ToList(),
            Scelte = _scelte.ToList(),
            VersionePesiAttivaId = _versionePesiAttivaId
        };
        return JsonSerializer.Serialize(data, _jsonOptions);
    }

    /// <summary>
    /// Importa dati da formato JSON, sostituendo i dati correnti.
    /// </summary>
    public void ImportaJson(string json)
    {
        var data = JsonSerializer.Deserialize<KnonetData>(json, _jsonOptions);
        if (data == null) return;

        _aree.Clear();
        _concetti.Clear();
        _connessioni.Clear();
        _versioniPesi.Clear();
        _scelte.Clear();

        _aree.AddRange(data.Aree);
        _concetti.AddRange(data.Concetti);
        _connessioni.AddRange(data.Connessioni);
        _versioniPesi.AddRange(data.VersioniPesi);
        _scelte.AddRange(data.Scelte);
        _versionePesiAttivaId = data.VersionePesiAttivaId;

        NotificaCambiamento();
    }

    /// <summary>
    /// Esporta una selezione di concetti nel formato .knn.
    /// </summary>
    public string EsportaSelezioneKnn(IEnumerable<Guid> concettiIds)
    {
        var ids = concettiIds.ToHashSet();
        var concettiSelezionati = _concetti.Where(c => ids.Contains(c.Id)).ToList();
        var connInterne = GetConnessioniInterne(ids);
        var connEsterne = GetConnessioniEsterne(ids).Select(c =>
        {
            var altroId = ids.Contains(c.ConcettoSorgenteId) ? c.ConcettoDestinazioneId : c.ConcettoSorgenteId;
            var altroConcetto = GetConcetto(altroId);
            var area = altroConcetto != null ? GetArea(altroConcetto.AreaId) : null;
            return new ConnessioneEsterna
            {
                Connessione = c,
                AreaEsternaId = area?.Id ?? Guid.Empty,
                NomeAreaEsterna = area?.Nome ?? "Sconosciuta"
            };
        }).ToList();

        var export = new KnnExportData
        {
            Concetti = concettiSelezionati,
            ConnessioniInterne = connInterne,
            ConnessioniEsterne = connEsterne
        };

        return JsonSerializer.Serialize(export, _jsonOptions);
    }

    // ==================== DATI DI ESEMPIO ====================

    /// <summary>
    /// Popola il sistema con i dati di esempio "La valutazione della sicurezza di un nuovo farmaco".
    /// </summary>
    private void PopolaDatiEsempio()
    {
        // === AREE ===

        // Radice
        var reteComune = new Area
        {
            Nome = "Rete Comune",
            Descrizione = "Area radice che contiene tutte le sotto-aree della rete di conoscenza",
            Tipo = TipoArea.Contenitore,
            AreaParenteId = null,
            Accesso = LivelloAccesso.Pubblico,
            Colore = "#455A64"
        };

        // Conoscenza Medica Generale (Foglia diretta sotto radice)
        var conoscenzaMedica = new Area
        {
            Nome = "Conoscenza Medica Generale",
            Descrizione = "Concetti fondamentali condivisi dalla comunità medico-scientifica",
            Tipo = TipoArea.Foglia,
            AreaParenteId = reteComune.Id,
            Accesso = LivelloAccesso.Pubblico,
            Colore = "#1B5E20"
        };

        // Università di Bologna (Contenitore)
        var unibo = new Area
        {
            Nome = "Università di Bologna",
            Descrizione = "Area contenitore per le facoltà dell'Università di Bologna",
            Tipo = TipoArea.Contenitore,
            AreaParenteId = reteComune.Id,
            Accesso = LivelloAccesso.Pubblico,
            Colore = "#B71C1C"
        };

        // Facoltà di Farmacia (Contenitore)
        var farmacia = new Area
        {
            Nome = "Facoltà di Farmacia",
            Descrizione = "Ricerche farmacologiche dell'ateneo",
            Tipo = TipoArea.Contenitore,
            AreaParenteId = unibo.Id,
            Accesso = LivelloAccesso.Pubblico,
            Colore = "#4A148C"
        };

        // Progetto Farmaco Alpha (Foglia)
        var progettoAlpha = new Area
        {
            Nome = "Progetto Farmaco Alpha",
            Descrizione = "Studio di fase III per il farmaco Alpha - analgesico di nuova generazione",
            Tipo = TipoArea.Foglia,
            AreaParenteId = farmacia.Id,
            Accesso = LivelloAccesso.Privato,
            Colore = "#7B1FA2"
        };

        // Progetto Farmaco Beta (Foglia)
        var progettoBeta = new Area
        {
            Nome = "Progetto Farmaco Beta",
            Descrizione = "Studio preclinico per il farmaco Beta - antibiotico sperimentale",
            Tipo = TipoArea.Foglia,
            AreaParenteId = farmacia.Id,
            Accesso = LivelloAccesso.Privato,
            Colore = "#9C27B0"
        };

        // Facoltà di Medicina (Contenitore)
        var medicina = new Area
        {
            Nome = "Facoltà di Medicina",
            Descrizione = "Ricerche mediche dell'ateneo",
            Tipo = TipoArea.Contenitore,
            AreaParenteId = unibo.Id,
            Accesso = LivelloAccesso.Pubblico,
            Colore = "#0D47A1"
        };

        // Ricerca Effetti Collaterali (Foglia)
        var ricercaEffetti = new Area
        {
            Nome = "Ricerca Effetti Collaterali",
            Descrizione = "Studio sistematico degli effetti collaterali dei farmaci in sperimentazione",
            Tipo = TipoArea.Foglia,
            AreaParenteId = medicina.Id,
            Accesso = LivelloAccesso.Condiviso,
            Colore = "#1565C0"
        };

        // Imposta sotto-aree
        reteComune.SottoAreeIds = new List<Guid> { conoscenzaMedica.Id, unibo.Id };
        unibo.SottoAreeIds = new List<Guid> { farmacia.Id, medicina.Id };
        farmacia.SottoAreeIds = new List<Guid> { progettoAlpha.Id, progettoBeta.Id };
        medicina.SottoAreeIds = new List<Guid> { ricercaEffetti.Id };

        _aree.AddRange(new[] { reteComune, conoscenzaMedica, unibo, farmacia, progettoAlpha, progettoBeta, medicina, ricercaEffetti });

        // === CONCETTI - Conoscenza Medica Generale ===

        var cMed1 = new Concetto
        {
            Titolo = "Il principio di non maleficenza (primum non nocere)",
            Descrizione = "Principio fondamentale dell'etica medica: prima di tutto, non nuocere al paziente",
            Tipologia = TipologiaConcetto.FattoCerto,
            AreaId = conoscenzaMedica.Id,
            Tags = new List<string> { "etica", "principi", "medicina" }
        };

        var cMed2 = new Concetto
        {
            Titolo = "Trial clinici randomizzati sono il gold standard",
            Descrizione = "I trial clinici controllati randomizzati (RCT) rappresentano il massimo livello di evidenza scientifica",
            Tipologia = TipologiaConcetto.TeoriaScientifica,
            AreaId = conoscenzaMedica.Id,
            Tags = new List<string> { "metodologia", "evidenza", "RCT" }
        };

        var cMed3 = new Concetto
        {
            Titolo = "Effetto placebo influenza i risultati",
            Descrizione = "L'effetto placebo può produrre miglioramenti misurabili nei pazienti, confondendo i risultati",
            Tipologia = TipologiaConcetto.FattoProbabile,
            AreaId = conoscenzaMedica.Id,
            Tags = new List<string> { "placebo", "metodologia" }
        };

        var cMed4 = new Concetto
        {
            Titolo = "Farmacovigilanza post-marketing obbligatoria",
            Descrizione = "Dopo l'approvazione di un farmaco, è obbligatorio il monitoraggio continuo degli effetti avversi",
            Tipologia = TipologiaConcetto.FattoCerto,
            AreaId = conoscenzaMedica.Id,
            Tags = new List<string> { "farmacovigilanza", "normativa", "sicurezza" }
        };

        conoscenzaMedica.ConcettiIds = new List<Guid> { cMed1.Id, cMed2.Id, cMed3.Id, cMed4.Id };

        // === CONCETTI - Progetto Farmaco Alpha (almeno 8) ===

        var cAlpha1 = new Concetto
        {
            Titolo = "Farmaco Alpha riduce il dolore del 40%",
            Descrizione = "I risultati del trial di fase II mostrano una riduzione media del dolore del 40% rispetto al placebo",
            Tipologia = TipologiaConcetto.FattoProbabile,
            AreaId = progettoAlpha.Id,
            Tags = new List<string> { "efficacia", "fase-II", "dolore" }
        };

        var cAlpha2 = new Concetto
        {
            Titolo = "Meccanismo d'azione via recettori NMDA",
            Descrizione = "Il farmaco Alpha agisce bloccando selettivamente i recettori NMDA nel sistema nervoso centrale",
            Tipologia = TipologiaConcetto.TeoriaScientifica,
            AreaId = progettoAlpha.Id,
            Tags = new List<string> { "meccanismo", "NMDA", "neurologia" }
        };

        var cAlpha3 = new Concetto
        {
            Titolo = "Se il meccanismo NMDA è confermato, effetti collaterali cognitivi sono probabili",
            Descrizione = "Deduzione basata sulla letteratura: i bloccanti NMDA possono causare deficit cognitivi",
            Tipologia = TipologiaConcetto.Deduzione,
            AreaId = progettoAlpha.Id,
            Tags = new List<string> { "deduzione", "effetti-collaterali", "cognitivo" }
        };

        var cAlpha4 = new Concetto
        {
            Titolo = "Dr. Rossi riporta miglioramenti inattesi nei pazienti anziani",
            Descrizione = "Testimonianza del Dr. Rossi durante il convegno di Bologna: i pazienti over-65 mostrano benefici superiori",
            Tipologia = TipologiaConcetto.Testimonianza,
            AreaId = progettoAlpha.Id,
            Tags = new List<string> { "testimonianza", "anziani", "efficacia" }
        };

        var cAlpha5 = new Concetto
        {
            Titolo = "Il campione di 500 pazienti è statisticamente significativo",
            Descrizione = "Sillogismo: se N>300 è sufficiente per il 95% di confidenza, e N=500, allora il campione è significativo",
            Tipologia = TipologiaConcetto.Sillogismo,
            AreaId = progettoAlpha.Id,
            Tags = new List<string> { "statistica", "campione", "significatività" }
        };

        var cAlpha6 = new Concetto
        {
            Titolo = "Alpha potrebbe sostituire gli oppioidi per il dolore cronico",
            Descrizione = "Ipotesi ambiziosa che richiede ulteriori studi: Alpha come alternativa non-oppioide",
            Tipologia = TipologiaConcetto.Ipotesi,
            AreaId = progettoAlpha.Id,
            Tags = new List<string> { "ipotesi", "oppioidi", "alternativa" }
        };

        var cAlpha7 = new Concetto
        {
            Titolo = "I dati suggeriscono un pattern dose-risposta lineare",
            Descrizione = "Analisi induttiva dei dati di fase II: i benefici crescono linearmente con la dose fino a 200mg",
            Tipologia = TipologiaConcetto.Induzione,
            AreaId = progettoAlpha.Id,
            Tags = new List<string> { "dose-risposta", "induzione", "analisi" }
        };

        var cAlpha8 = new Concetto
        {
            Titolo = "Il comitato etico potrebbe richiedere il blocco del trial",
            Descrizione = "Opinione del ricercatore principale: se emergono effetti collaterali gravi, il comitato bloccherà lo studio",
            Tipologia = TipologiaConcetto.Opinione,
            AreaId = progettoAlpha.Id,
            Tags = new List<string> { "etica", "opinione", "rischio" }
        };

        progettoAlpha.ConcettiIds = new List<Guid>
            { cAlpha1.Id, cAlpha2.Id, cAlpha3.Id, cAlpha4.Id, cAlpha5.Id, cAlpha6.Id, cAlpha7.Id, cAlpha8.Id };

        // === CONCETTI - Progetto Farmaco Beta (almeno 4) ===

        var cBeta1 = new Concetto
        {
            Titolo = "Farmaco Beta mostra attività antibatterica in vitro",
            Descrizione = "Test di laboratorio confermano l'efficacia contro ceppi resistenti di Staphylococcus aureus",
            Tipologia = TipologiaConcetto.FattoCerto,
            AreaId = progettoBeta.Id,
            Tags = new List<string> { "in-vitro", "antibatterico", "MRSA" }
        };

        var cBeta2 = new Concetto
        {
            Titolo = "L'efficacia in vivo potrebbe essere inferiore",
            Descrizione = "Ipotesi basata su precedenti farmaci con risultati promettenti in vitro ma deludenti in vivo",
            Tipologia = TipologiaConcetto.Ipotesi,
            AreaId = progettoBeta.Id,
            Tags = new List<string> { "in-vivo", "ipotesi", "biodisponibilità" }
        };

        var cBeta3 = new Concetto
        {
            Titolo = "Struttura molecolare simile a cefalosporine di III generazione",
            Descrizione = "Analisi strutturale mostra somiglianze con antibiotici noti, suggerendo meccanismo d'azione simile",
            Tipologia = TipologiaConcetto.TeoriaScientifica,
            AreaId = progettoBeta.Id,
            Tags = new List<string> { "struttura", "cefalosporine", "analogia" }
        };

        var cBeta4 = new Concetto
        {
            Titolo = "Il costo di produzione rende Beta competitivo sul mercato",
            Descrizione = "Analisi economica preliminare: il costo di sintesi di Beta è il 30% inferiore rispetto ai competitor",
            Tipologia = TipologiaConcetto.Induzione,
            AreaId = progettoBeta.Id,
            Tags = new List<string> { "economia", "produzione", "competitività" }
        };

        progettoBeta.ConcettiIds = new List<Guid> { cBeta1.Id, cBeta2.Id, cBeta3.Id, cBeta4.Id };

        // === CONCETTI - Ricerca Effetti Collaterali (almeno 4) ===

        var cEff1 = new Concetto
        {
            Titolo = "Nausea riportata nel 15% dei pazienti Alpha",
            Descrizione = "Dato raccolto durante il trial di fase II: il 15% dei pazienti trattati con Alpha riferisce nausea",
            Tipologia = TipologiaConcetto.FattoProbabile,
            AreaId = ricercaEffetti.Id,
            Tags = new List<string> { "nausea", "effetto-collaterale", "Alpha" }
        };

        var cEff2 = new Concetto
        {
            Titolo = "Cefalea correlata alla dose nel gruppo 200mg",
            Descrizione = "Induzione dai dati: la cefalea compare prevalentemente nel gruppo a dosaggio più alto",
            Tipologia = TipologiaConcetto.Induzione,
            AreaId = ricercaEffetti.Id,
            Tags = new List<string> { "cefalea", "dose-dipendente", "Alpha" }
        };

        var cEff3 = new Concetto
        {
            Titolo = "Nessun effetto epatotossico rilevato",
            Descrizione = "I marker epatici rimangono nella norma in tutti i gruppi di trattamento",
            Tipologia = TipologiaConcetto.FattoCerto,
            AreaId = ricercaEffetti.Id,
            Tags = new List<string> { "fegato", "sicurezza", "epatotossicità" }
        };

        var cEff4 = new Concetto
        {
            Titolo = "Possibile interazione con farmaci anticoagulanti",
            Descrizione = "Opinione basata su analogie strutturali: Alpha potrebbe interferire con warfarin",
            Tipologia = TipologiaConcetto.Opinione,
            AreaId = ricercaEffetti.Id,
            Tags = new List<string> { "interazione", "anticoagulanti", "warfarin" }
        };

        ricercaEffetti.ConcettiIds = new List<Guid> { cEff1.Id, cEff2.Id, cEff3.Id, cEff4.Id };

        // Aggiungi tutti i concetti
        _concetti.AddRange(new[]
        {
            cMed1, cMed2, cMed3, cMed4,
            cAlpha1, cAlpha2, cAlpha3, cAlpha4, cAlpha5, cAlpha6, cAlpha7, cAlpha8,
            cBeta1, cBeta2, cBeta3, cBeta4,
            cEff1, cEff2, cEff3, cEff4
        });

        // === Concetto ospite: cMed2 (Trial clinici) è ospite in Progetto Alpha ===
        var cMed2Ospite = new Concetto
        {
            Id = cMed2.Id, // stesso Id del concetto nativo
            Titolo = cMed2.Titolo,
            Descrizione = cMed2.Descrizione,
            Tipologia = cMed2.Tipologia,
            AreaId = conoscenzaMedica.Id, // area nativa rimane la stessa
            IsNativo = false,
            Tags = cMed2.Tags,
            DataCreazione = cMed2.DataCreazione
        };
        // Aggiungo solo il riferimento nell'area Alpha (l'oggetto concetto resta lo stesso)
        progettoAlpha.ConcettiIds.Add(cMed2.Id);

        // === CONNESSIONI ===

        // Connessioni interne a Progetto Alpha
        _connessioni.Add(new Connessione
        {
            ConcettoSorgenteId = cAlpha2.Id,
            ConcettoDestinazioneId = cAlpha3.Id,
            Tipologia = TipologiaConnessione.Supporta,
            Peso = 0.9,
            Nota = "Il meccanismo NMDA supporta la deduzione sugli effetti cognitivi"
        });

        _connessioni.Add(new Connessione
        {
            ConcettoSorgenteId = cAlpha1.Id,
            ConcettoDestinazioneId = cAlpha6.Id,
            Tipologia = TipologiaConnessione.Supporta,
            Peso = 0.7,
            Nota = "L'efficacia del 40% supporta l'ipotesi di sostituzione oppioidi"
        });

        _connessioni.Add(new Connessione
        {
            ConcettoSorgenteId = cAlpha5.Id,
            ConcettoDestinazioneId = cAlpha1.Id,
            Tipologia = TipologiaConnessione.Supporta,
            Peso = 0.85,
            Nota = "La significatività statistica rafforza il dato sull'efficacia"
        });

        _connessioni.Add(new Connessione
        {
            ConcettoSorgenteId = cAlpha3.Id,
            ConcettoDestinazioneId = cAlpha8.Id,
            Tipologia = TipologiaConnessione.Supporta,
            Peso = 0.6,
            Nota = "I possibili effetti cognitivi supportano il rischio di blocco etico"
        });

        _connessioni.Add(new Connessione
        {
            ConcettoSorgenteId = cAlpha7.Id,
            ConcettoDestinazioneId = cAlpha1.Id,
            Tipologia = TipologiaConnessione.Supporta,
            Peso = 0.75,
            Nota = "Il pattern dose-risposta conferma l'efficacia"
        });

        _connessioni.Add(new Connessione
        {
            ConcettoSorgenteId = cAlpha4.Id,
            ConcettoDestinazioneId = cAlpha1.Id,
            Tipologia = TipologiaConnessione.Supporta,
            Peso = 0.5,
            Nota = "Testimonianza a supporto dell'efficacia"
        });

        _connessioni.Add(new Connessione
        {
            ConcettoSorgenteId = cAlpha6.Id,
            ConcettoDestinazioneId = cAlpha8.Id,
            Tipologia = TipologiaConnessione.Contraddice,
            IsBidirezionale = true,
            Peso = 0.4,
            Nota = "L'ambizione di sostituire oppioidi contrasta con il rischio di blocco"
        });

        // Connessioni interne a Conoscenza Medica
        _connessioni.Add(new Connessione
        {
            ConcettoSorgenteId = cMed1.Id,
            ConcettoDestinazioneId = cMed4.Id,
            Tipologia = TipologiaConnessione.Supporta,
            Peso = 0.95,
            Nota = "Il principio di non maleficenza fonda la farmacovigilanza"
        });

        _connessioni.Add(new Connessione
        {
            ConcettoSorgenteId = cMed2.Id,
            ConcettoDestinazioneId = cMed3.Id,
            Tipologia = TipologiaConnessione.DipendeDa,
            Peso = 0.8,
            Nota = "I trial RCT devono tenere conto dell'effetto placebo"
        });

        // Connessioni CROSS-AREA (tra aree diverse)

        // Alpha <-> Conoscenza Medica (nodo hub: cAlpha1 collegato a 3+ aree)
        _connessioni.Add(new Connessione
        {
            ConcettoSorgenteId = cMed2.Id,
            ConcettoDestinazioneId = cAlpha5.Id,
            Tipologia = TipologiaConnessione.Supporta,
            Peso = 0.9,
            Nota = "Il gold standard RCT supporta la significatività del campione"
        });

        _connessioni.Add(new Connessione
        {
            ConcettoSorgenteId = cMed1.Id,
            ConcettoDestinazioneId = cAlpha3.Id,
            Tipologia = TipologiaConnessione.Supporta,
            Peso = 0.85,
            Nota = "Il primum non nocere obbliga a investigare gli effetti cognitivi"
        });

        // Alpha <-> Ricerca Effetti Collaterali
        _connessioni.Add(new Connessione
        {
            ConcettoSorgenteId = cAlpha3.Id,
            ConcettoDestinazioneId = cEff1.Id,
            Tipologia = TipologiaConnessione.Supporta,
            Peso = 0.7,
            Nota = "La deduzione sugli effetti cognitivi è correlata alla nausea riportata"
        });

        _connessioni.Add(new Connessione
        {
            ConcettoSorgenteId = cAlpha7.Id,
            ConcettoDestinazioneId = cEff2.Id,
            Tipologia = TipologiaConnessione.Supporta,
            Peso = 0.8,
            Nota = "Il pattern dose-risposta spiega la cefalea dose-dipendente"
        });

        _connessioni.Add(new Connessione
        {
            ConcettoSorgenteId = cEff3.Id,
            ConcettoDestinazioneId = cAlpha1.Id,
            Tipologia = TipologiaConnessione.Supporta,
            Peso = 0.65,
            Nota = "L'assenza di epatotossicità supporta la sicurezza generale"
        });

        // Alpha <-> Beta (rende cAlpha1 un nodo hub con 3+ aree esterne)
        _connessioni.Add(new Connessione
        {
            ConcettoSorgenteId = cAlpha2.Id,
            ConcettoDestinazioneId = cBeta3.Id,
            Tipologia = TipologiaConnessione.Equivale,
            IsBidirezionale = true,
            Peso = 0.3,
            Nota = "Entrambi i farmaci hanno basi in strutture molecolari note"
        });

        // Beta <-> Ricerca Effetti
        _connessioni.Add(new Connessione
        {
            ConcettoSorgenteId = cBeta1.Id,
            ConcettoDestinazioneId = cEff3.Id,
            Tipologia = TipologiaConnessione.Precede,
            Peso = 0.5,
            Nota = "La conferma antibatterica in vitro precede l'analisi degli effetti collaterali"
        });

        // Connessioni interne Beta
        _connessioni.Add(new Connessione
        {
            ConcettoSorgenteId = cBeta1.Id,
            ConcettoDestinazioneId = cBeta2.Id,
            Tipologia = TipologiaConnessione.Contraddice,
            IsBidirezionale = true,
            Peso = 0.6,
            Nota = "L'efficacia in vitro contrasta con il dubbio in vivo"
        });

        _connessioni.Add(new Connessione
        {
            ConcettoSorgenteId = cBeta3.Id,
            ConcettoDestinazioneId = cBeta1.Id,
            Tipologia = TipologiaConnessione.Esemplifica,
            Peso = 0.7,
            Nota = "La struttura molecolare esemplifica il motivo dell'attività antibatterica"
        });

        // Connessioni interne Ricerca Effetti
        _connessioni.Add(new Connessione
        {
            ConcettoSorgenteId = cEff1.Id,
            ConcettoDestinazioneId = cEff2.Id,
            Tipologia = TipologiaConnessione.Supporta,
            Peso = 0.75,
            Nota = "La nausea e la cefalea sono entrambi effetti avversi del trial Alpha"
        });

        // === VERSIONE PESI ===

        var versioneStandard = VersionePesi.CreaDefault(
            "Standard Scientifico",
            "Pesi epistemici basati sullo standard scientifico occidentale"
        );
        _versioniPesi.Add(versioneStandard);
        _versionePesiAttivaId = versioneStandard.Id;

        // === SCELTE per Progetto Farmaco Alpha ===

        var scelta1 = new Scelta
        {
            Titolo = "Procedere con il trial di fase III",
            Descrizione = "Decidere se avviare il costoso trial di fase III basandosi sulle evidenze attuali",
            AreaId = progettoAlpha.Id,
            ConcettiAFavoreIds = new List<Guid> { cAlpha1.Id, cAlpha5.Id, cAlpha4.Id, cAlpha7.Id, cEff3.Id },
            ConcettiControIds = new List<Guid> { cAlpha3.Id, cAlpha8.Id, cEff1.Id }
        };

        var scelta2 = new Scelta
        {
            Titolo = "Proporre Alpha come alternativa agli oppioidi",
            Descrizione = "Valutare se i dati attuali supportano la proposta di Alpha come alternativa non-oppioide",
            AreaId = progettoAlpha.Id,
            ConcettiAFavoreIds = new List<Guid> { cAlpha1.Id, cAlpha6.Id, cAlpha2.Id },
            ConcettiControIds = new List<Guid> { cAlpha3.Id, cEff2.Id, cEff4.Id }
        };

        _scelte.AddRange(new[] { scelta1, scelta2 });
    }
}
