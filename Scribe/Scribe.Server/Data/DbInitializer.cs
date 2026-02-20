using Microsoft.EntityFrameworkCore;
using Scribe.Server.Entities;
using Scribe.Shared.Models;

namespace Scribe.Server.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(ScribeDbContext db)
    {
        await db.Database.EnsureCreatedAsync();

        // Seed initial AppSettings if missing
        if (!await db.Settings.AnyAsync())
        {
            db.Settings.Add(new AppSettings { Id = 1 });
            await db.SaveChangesAsync();
        }

        // Seed a sample Major Release + actions if DB is empty
        if (!await db.Releases.AnyAsync())
        {
            var release = new AppRelease
            {
                Code        = "1.0.0",
                Type        = ReleaseType.Major,
                Description = "Prima release applicativo - training iniziale Scribe",
                TrainingDate = new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc),
                IsActive    = true
            };
            db.Releases.Add(release);
            await db.SaveChangesAsync();

            var actions = new[]
            {
                new AppAction
                {
                    Name           = "Login Applicativo",
                    Description    = "Esegue il login all'applicativo con le credenziali fornite",
                    ReleaseId      = release.Id,
                    ActionKey      = "APP_LOGIN",
                    TrainingPrompt = "Naviga alla pagina di login. Inserisci username nel campo 'Username' e password nel campo 'Password'. Clicca il pulsante 'Accedi'. Verifica che la dashboard sia visibile.",
                    IsActive       = true
                },
                new AppAction
                {
                    Name           = "Inserimento Ordine",
                    Description    = "Inserisce un nuovo ordine di vendita nel sistema",
                    ReleaseId      = release.Id,
                    ActionKey      = "INSERT_ORDER",
                    TrainingPrompt = "Naviga a Vendite > Ordini > Nuovo Ordine. Compila i campi: Cliente, Data Ordine, Articoli. Salva l'ordine. Verifica il numero ordine generato.",
                    IsActive       = true
                },
                new AppAction
                {
                    Name           = "Ricerca Cliente",
                    Description    = "Ricerca un cliente nell'anagrafica",
                    ReleaseId      = release.Id,
                    ActionKey      = "SEARCH_CUSTOMER",
                    TrainingPrompt = "Naviga ad Anagrafica > Clienti. Inserisci il codice o nome nel campo di ricerca. Premi Cerca. Verifica i risultati.",
                    IsActive       = true
                }
            };
            db.Actions.AddRange(actions);
            await db.SaveChangesAsync();
        }
    }
}
