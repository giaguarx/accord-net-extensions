using Microsoft.EntityFrameworkCore;
using Scribe.Server.Entities;
using Scribe.Shared.Models;

namespace Scribe.Server.Data;

public static class DbInitializer
{
    /// <summary>
    /// Base URL of the Demo ERP. Agents will navigate here to execute steps.
    /// Change this if DemoErp runs on a different port.
    /// </summary>
    public const string DemoErpBaseUrl = "http://localhost:5050";

    public static async Task InitializeAsync(ScribeDbContext db)
    {
        await db.Database.EnsureCreatedAsync();

        if (!await db.Settings.AnyAsync())
        {
            db.Settings.Add(new AppSettings { Id = 1 });
            await db.SaveChangesAsync();
        }

        if (!await db.Releases.AnyAsync())
        {
            var release = new AppRelease
            {
                Code         = "1.0.0",
                Type         = ReleaseType.Major,
                Description  = "Prima release GestERP – training iniziale Scribe",
                TrainingDate = new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc),
                IsActive     = true
            };
            db.Releases.Add(release);
            await db.SaveChangesAsync();

            // Each step:
            //   type      -> navigate / fill / select / click / expect / wait
            //   selector  -> CSS selector on the DemoErp page
            //   field     -> key in the operation InputData JSON
            //   value     -> static value (when field is not used)
            //   description -> shown in logs / block reports
            //   optional  -> if true, missing element does NOT cause a block

            var actions = new[]
            {
                new AppAction
                {
                    Name           = "Login Applicativo",
                    Description    = "Esegue il login a GestERP con le credenziali fornite",
                    ReleaseId      = release.Id,
                    ActionKey      = "APP_LOGIN",
                    IsActive       = true,
                    TrainingPrompt = "{\"baseUrl\":\"http://localhost:5050\",\"steps\":["
                        + "{\"type\":\"navigate\",\"url\":\"/Login\",\"description\":\"Apertura pagina login\"},"
                        + "{\"type\":\"expect\",\"selector\":\"#Username\",\"description\":\"Campo username visibile\"},"
                        + "{\"type\":\"fill\",\"selector\":\"#Username\",\"field\":\"username\",\"description\":\"Inserimento username\"},"
                        + "{\"type\":\"fill\",\"selector\":\"#Password\",\"field\":\"password\",\"description\":\"Inserimento password\"},"
                        + "{\"type\":\"click\",\"selector\":\"#login-btn\",\"description\":\"Click Accedi\"},"
                        + "{\"type\":\"expect\",\"selector\":\"#stat-clienti\",\"description\":\"Dashboard visibile dopo login\",\"waitMs\":800}"
                        + "]}"
                },

                new AppAction
                {
                    Name           = "Inserimento Cliente",
                    Description    = "Inserisce un nuovo cliente nell'anagrafica",
                    ReleaseId      = release.Id,
                    ActionKey      = "INSERT_CUSTOMER",
                    IsActive       = true,
                    TrainingPrompt = "{\"baseUrl\":\"http://localhost:5050\",\"steps\":["
                        + "{\"type\":\"navigate\",\"url\":\"/Clienti/Nuovo\",\"description\":\"Apertura form nuovo cliente\"},"
                        + "{\"type\":\"expect\",\"selector\":\"#form-nuovo-cliente\",\"description\":\"Form cliente visibile\"},"
                        + "{\"type\":\"fill\",\"selector\":\"#Nome\",\"field\":\"nome\",\"description\":\"Inserimento nome\"},"
                        + "{\"type\":\"fill\",\"selector\":\"#Cognome\",\"field\":\"cognome\",\"description\":\"Inserimento cognome\"},"
                        + "{\"type\":\"fill\",\"selector\":\"#Email\",\"field\":\"email\",\"description\":\"Inserimento email\"},"
                        + "{\"type\":\"fill\",\"selector\":\"#Telefono\",\"field\":\"telefono\",\"description\":\"Inserimento telefono\",\"optional\":true},"
                        + "{\"type\":\"fill\",\"selector\":\"#CodiceFiscale\",\"field\":\"codiceFiscale\",\"description\":\"Inserimento CF\",\"optional\":true},"
                        + "{\"type\":\"click\",\"selector\":\"#btn-salva-cliente\",\"description\":\"Click Salva Cliente\"},"
                        + "{\"type\":\"expect\",\"selector\":\"#conferma-salvataggio\",\"description\":\"Conferma salvataggio visibile\",\"waitMs\":500}"
                        + "]}"
                },

                new AppAction
                {
                    Name           = "Ricerca Cliente",
                    Description    = "Ricerca un cliente nell'anagrafica per nome, email o codice fiscale",
                    ReleaseId      = release.Id,
                    ActionKey      = "SEARCH_CUSTOMER",
                    IsActive       = true,
                    TrainingPrompt = "{\"baseUrl\":\"http://localhost:5050\",\"steps\":["
                        + "{\"type\":\"navigate\",\"url\":\"/Clienti\",\"description\":\"Apertura lista clienti\"},"
                        + "{\"type\":\"expect\",\"selector\":\"#form-ricerca-cliente\",\"description\":\"Barra di ricerca visibile\"},"
                        + "{\"type\":\"fill\",\"selector\":\"#Ricerca\",\"field\":\"query\",\"description\":\"Inserimento termine di ricerca\"},"
                        + "{\"type\":\"click\",\"selector\":\"#btn-cerca\",\"description\":\"Click Cerca\"},"
                        + "{\"type\":\"expect\",\"selector\":\"#tabella-clienti\",\"description\":\"Tabella risultati visibile\",\"waitMs\":300}"
                        + "]}"
                },

                new AppAction
                {
                    Name           = "Inserimento Ordine",
                    Description    = "Inserisce un nuovo ordine di vendita",
                    ReleaseId      = release.Id,
                    ActionKey      = "INSERT_ORDER",
                    IsActive       = true,
                    TrainingPrompt = "{\"baseUrl\":\"http://localhost:5050\",\"steps\":["
                        + "{\"type\":\"navigate\",\"url\":\"/Ordini/Nuovo\",\"description\":\"Apertura form nuovo ordine\"},"
                        + "{\"type\":\"expect\",\"selector\":\"#form-nuovo-ordine\",\"description\":\"Form ordine visibile\"},"
                        + "{\"type\":\"select\",\"selector\":\"#ClienteId\",\"field\":\"clienteId\",\"description\":\"Selezione cliente\"},"
                        + "{\"type\":\"fill\",\"selector\":\"#DataOrdine\",\"field\":\"dataOrdine\",\"description\":\"Inserimento data ordine\"},"
                        + "{\"type\":\"fill\",\"selector\":\"#Articoli\",\"field\":\"articoli\",\"description\":\"Inserimento articoli\"},"
                        + "{\"type\":\"fill\",\"selector\":\"#Importo\",\"field\":\"importo\",\"description\":\"Inserimento importo\",\"optional\":true},"
                        + "{\"type\":\"fill\",\"selector\":\"#Note\",\"field\":\"note\",\"description\":\"Inserimento note\",\"optional\":true},"
                        + "{\"type\":\"click\",\"selector\":\"#btn-salva-ordine\",\"description\":\"Click Salva Ordine\"},"
                        + "{\"type\":\"expect\",\"selector\":\"#conferma-ordine\",\"description\":\"Conferma ordine visibile\",\"waitMs\":500}"
                        + "]}"
                },

                new AppAction
                {
                    Name           = "Verifica Dashboard",
                    Description    = "Naviga alla dashboard e verifica i contatori principali",
                    ReleaseId      = release.Id,
                    ActionKey      = "CHECK_DASHBOARD",
                    IsActive       = true,
                    TrainingPrompt = "{\"baseUrl\":\"http://localhost:5050\",\"steps\":["
                        + "{\"type\":\"navigate\",\"url\":\"/\",\"description\":\"Apertura dashboard\"},"
                        + "{\"type\":\"expect\",\"selector\":\"#stat-clienti\",\"description\":\"Contatore clienti visibile\"},"
                        + "{\"type\":\"expect\",\"selector\":\"#stat-ordini\",\"description\":\"Contatore ordini visibile\"},"
                        + "{\"type\":\"wait\",\"waitMs\":1000,\"description\":\"Attesa per screenshot dashboard\"}"
                        + "]}"
                }
            };

            db.Actions.AddRange(actions);
            await db.SaveChangesAsync();
        }
    }
}
