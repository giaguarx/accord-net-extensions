# Scribe AI Agent – Sistema di Controllo

## Panoramica

Scribe è un sistema di agenti di Intelligenza Artificiale (basati su GPT-4o) che operano su una VM tramite tastiera virtuale e vision-based, per automatizzare operazioni su applicativi ERP/CRM e simili.

Questo repository contiene l'**applicazione di controllo** realizzata in **.NET 8 / Blazor WebAssembly**.

---

## Architettura

```
Scribe/
├── Scribe.sln
├── Scribe.Shared/          # Modelli DTO condivisi (Client ↔ Server)
├── Scribe.Server/          # ASP.NET Core 8 Web API + host Blazor WASM
│   ├── Controllers/        # REST API (Agents, Operations, Releases, Settings)
│   ├── Data/               # EF Core DbContext + DbInitializer (SQLite)
│   ├── Entities/           # Modelli database
│   └── Services/           # Business logic + background orchestrator
└── Scribe.Client/          # Blazor WebAssembly (SPA)
    ├── Pages/              # Dashboard, Operazioni, Storico Release, Log, Impostazioni
    ├── Components/         # Badge componenti riusabili
    └── Services/           # ScribeApiClient (HTTP verso il Server)
```

---

## Funzionalità MVP

### Dashboard (`/`)
- Configurazione dimensione pool agenti (aggiunta/rimozione automatica)
- Lista agenti con stato in tempo reale (aggiornamento ogni 5 s)
- Selezione multipla con checkbox → azioni batch:
  - **Assegna Operazione** (solo per agenti Disponibili)
  - **Stop Operazione** (solo per agenti Attivi)
  - **Vedi Log**

### Gestione Operazioni (`/operations`)
- Lista operazioni con filtri per data e stato
- Creazione nuova operazione: seleziona agente, aggiungi step (azione + dati JSON), pianifica orario
- Dettaglio step per step con stato di esecuzione e codici blocco
- Stop operazione in corso

### Storico Release (`/releases`) — sola lettura
- Lista di tutte le release (Major / Minor / Custom) con data di training
- Dettaglio azioni per release
- Visualizzazione priorità: Custom > Minor > Major

### Log Agenti (`/agent-logs`)
- Log attività filtrabili per agente e operazione
- Tab blocchi: lista blocchi con codice XXXX-NNN, stato mail, consecutività

### Impostazioni (`/settings`)
- Configurazione SMTP (host, porta, credenziali, email mittente/destinatario)
- Configurazione OpenAI (modello, API key)

---

## Stati Agente

| Stato | Descrizione |
|-------|-------------|
| **Disponibile** | Agente pronto, nessuna operazione in corso |
| **Attivo** | Sta eseguendo un'operazione |
| **Bloccato** | Stato effimero: rilevato mismatch layout/logica, invia mail e procede |
| **Errore** | Due blocchi consecutivi → agente fermato, richiede intervento manuale |

---

## Gestione Blocchi

Quando un agente rileva un mismatch:
1. Lo step va in stato **Bloccato**
2. Viene generato un codice blocco `XXXX-NNN` (codice agente + progressivo)
3. Viene inviata automaticamente una **mail di alert** con: pagina, dati input, screenshot, descrizione
4. Il codice blocco viene scritto nel log
5. L'agente **continua con lo step successivo**
6. Se il blocco successivo è **consecutivo** → agente va in stato **Errore**

---

## Priorità Release

```
Custom Release  >  Minor Release  >  Major Release
```

Quando una nuova release registra un'azione con lo stesso `ActionKey` di una precedente, la vecchia viene disattivata automaticamente (archiviata ma consultabile).

---

## Avvio rapido (sviluppo)

### Prerequisiti
- .NET 8 SDK
- SQLite (incluso nel package EF Core)

### Run
```bash
cd Scribe/Scribe.Server
dotnet run
```

L'app sarà disponibile su `https://localhost:5001`.

Il DB SQLite viene creato automaticamente in `%AppData%/Scribe/scribe.db` con dati di seed iniziali.

---

## Integrazione GPT-4o (TODO)

Il servizio `AgentOrchestratorService` contiene il metodo `ExecuteStepAsync` che attualmente restituisce una risposta simulata. Per collegare GPT-4o:

1. Configurare l'API Key in Impostazioni → OpenAI API Key
2. Implementare la chiamata a `OpenAI.Chat.ChatClient` con vision:
   - Cattura screenshot via RDP/VNC
   - Invia prompt + screenshot al modello
   - Interpreta la risposta per determinare: **successo**, **blocco** (mismatch), o **fallimento**
3. Implementare `SendKeys` via RDP per la digitazione
