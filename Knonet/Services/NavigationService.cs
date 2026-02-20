namespace Knonet.Services;

/// <summary>
/// Servizio per la gestione della navigazione e cronologia delle aree visitate.
/// </summary>
public class NavigationService
{
    private readonly List<Guid> _cronologia = new();
    private int _indiceCronologia = -1;
    
    /// <summary>
    /// Area corrente visualizzata (null se in vista aree senza selezione).
    /// </summary>
    public Guid? AreaCorrenteId { get; private set; }
    
    /// <summary>
    /// Area foglia selezionata per la vista grafo.
    /// </summary>
    public Guid? AreaFogliaSelezionataId { get; private set; }
    
    /// <summary>
    /// True se siamo nella vista grafo, false se nella vista aree.
    /// </summary>
    public bool IsVistaGrafo { get; private set; }
    
    /// <summary>
    /// Concetto da selezionare automaticamente dopo la navigazione.
    /// </summary>
    public Guid? ConcettoDaSelezionare { get; set; }
    
    public bool PuoTornareIndietro => _indiceCronologia > 0;
    public bool PuoAndareAvanti => _indiceCronologia < _cronologia.Count - 1;
    
    public event Action? OnChange;
    
    private void NotificaCambiamento() => OnChange?.Invoke();
    
    /// <summary>
    /// Naviga a un'area specifica, aggiungendola alla cronologia.
    /// </summary>
    public void NavigaAdArea(Guid areaId, bool isFoglia)
    {
        AreaCorrenteId = areaId;
        
        if (isFoglia)
        {
            AreaFogliaSelezionataId = areaId;
        }
        
        // Tronca la cronologia dal punto corrente in poi
        if (_indiceCronologia < _cronologia.Count - 1)
        {
            _cronologia.RemoveRange(_indiceCronologia + 1, _cronologia.Count - _indiceCronologia - 1);
        }
        
        _cronologia.Add(areaId);
        _indiceCronologia = _cronologia.Count - 1;
        
        NotificaCambiamento();
    }
    
    /// <summary>
    /// Entra nella vista grafo per l'area foglia selezionata.
    /// </summary>
    public void EntraVistaGrafo(Guid areaFogliaId)
    {
        AreaFogliaSelezionataId = areaFogliaId;
        AreaCorrenteId = areaFogliaId;
        IsVistaGrafo = true;
        
        NavigaAdArea(areaFogliaId, true);
        
        NotificaCambiamento();
    }
    
    /// <summary>
    /// Torna alla vista aree.
    /// </summary>
    public void TornaVistaAree()
    {
        IsVistaGrafo = false;
        NotificaCambiamento();
    }
    
    /// <summary>
    /// Seleziona un'area nella vista aree.
    /// </summary>
    public void SelezionaArea(Guid areaId, bool isFoglia)
    {
        AreaCorrenteId = areaId;
        if (isFoglia)
        {
            AreaFogliaSelezionataId = areaId;
        }
        else
        {
            AreaFogliaSelezionataId = null;
        }
        NotificaCambiamento();
    }
    
    /// <summary>
    /// Torna indietro nella cronologia.
    /// </summary>
    public void TornaIndietro()
    {
        if (!PuoTornareIndietro) return;
        _indiceCronologia--;
        AreaCorrenteId = _cronologia[_indiceCronologia];
        NotificaCambiamento();
    }
    
    /// <summary>
    /// Vai avanti nella cronologia.
    /// </summary>
    public void VaiAvanti()
    {
        if (!PuoAndareAvanti) return;
        _indiceCronologia++;
        AreaCorrenteId = _cronologia[_indiceCronologia];
        NotificaCambiamento();
    }
}
