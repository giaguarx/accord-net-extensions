namespace Scribe.DemoErp.Models;

public class Cliente
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Cognome { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Telefono { get; set; } = string.Empty;
    public string CodiceFiscale { get; set; } = string.Empty;
    public DateTime DataCreazione { get; set; } = DateTime.Now;

    public string NomeCompleto => $"{Nome} {Cognome}";
}

public class Ordine
{
    public int Id { get; set; }
    public string NumeroOrdine { get; set; } = string.Empty;
    public int ClienteId { get; set; }
    public string ClienteNome { get; set; } = string.Empty;
    public DateTime DataOrdine { get; set; } = DateTime.Today;
    public string Articoli { get; set; } = string.Empty;
    public decimal Importo { get; set; }
    public string Note { get; set; } = string.Empty;
    public string Stato { get; set; } = "Nuovo";
    public DateTime DataCreazione { get; set; } = DateTime.Now;
}

public class LoginModel
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
