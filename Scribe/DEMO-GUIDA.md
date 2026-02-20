# Scribe Demo – Guida di Avvio e Presentazione

## Prerequisiti (installazione una tantum)

1. **[.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)** (Windows x64)
2. **Playwright Chromium** – si installa automaticamente con lo script di avvio

---

## Avvio rapido

Doppio clic su **`avvia-demo.bat`**

Questo script:
1. Avvia **GestERP Demo** su `http://localhost:5050`
2. Avvia **Scribe Control App** su `http://localhost:5001`
3. Apre automaticamente il browser su Scribe

---

## Avvio manuale (due terminali separati)

**Terminale 1 – GestERP Demo:**
```cmd
cd Scribe\Scribe.DemoErp
dotnet run
```

**Terminale 2 – Scribe:**
```cmd
cd Scribe\Scribe.Server
dotnet run
```

**Prima esecuzione**: installa il browser Chromium per Playwright:
```cmd
cd Scribe\Scribe.Server
dotnet build
pwsh bin\Debug\net8.0\playwright.ps1 install chromium
```

---

## Scenario Demo Consigliato (10 minuti)

### Fase 1 – Mostrare GestERP (2 min)
1. Apri `http://localhost:5050` nel browser
2. Mostra la pagina di **login** (credenziali: `admin` / `demo1234`)
3. Fai vedere la **dashboard**, la lista **Clienti**, il form **Nuovo Ordine**
4. *"Questo è il gestionale su cui l'agente Scribe lavorerà in autonomia"*

---

### Fase 2 – Configurare il Pool (1 min)
1. Apri `http://localhost:5001` (Scribe Dashboard)
2. Imposta **dimensione pool = 2** → appaiono gli agenti `0001` e `0002`
3. *"Ogni agente è una sessione browser indipendente"*

---

### Fase 3 – Prima Operazione: Sequenza Completa (4 min)
1. Seleziona agente **0001** con la checkbox
2. Click **"Assegna Operazione"**
3. Compila:
   - **Nome**: `Demo – Inserimento Completo`
   - **Agente**: 0001
4. Aggiungi questi step in ordine:

   | Azione | Dati Input (JSON) |
   |--------|-------------------|
   | Login Applicativo | `{"username":"admin","password":"demo1234"}` |
   | Inserimento Cliente | `{"nome":"Sofia","cognome":"Conti","email":"sofia.conti@email.it","telefono":"333-9999999"}` |
   | Inserimento Ordine | `{"clienteId":"1","dataOrdine":"2025-06-15","articoli":"20x Prodotto Alpha","importo":"3000","note":"Demo Scribe"}` |
   | Verifica Dashboard | `{}` |

5. Click **"Crea e Avvia Operazione"**
6. **Si apre una finestra Chrome** → l'agente:
   - Naviga a `/Login` e digita le credenziali
   - Va a `/Clienti/Nuovo` e compila il form
   - Va a `/Ordini/Nuovo` e inserisce l'ordine
   - Ritorna alla Dashboard
7. Il dashboard Scribe mostra in tempo reale:
   - Agente 0001 → **Attivo** con nome operazione
   - Al termine → **Disponibile**

---

### Fase 4 – Mostrare i Log (1 min)
1. Click **"Vedi Log"** per agente 0001
2. Mostra la timeline degli step eseguiti con timestamp

---

### Fase 5 – Demo Blocco (2 min, opzionale)
1. Crea una seconda operazione con questo step:
   - Azione: **Inserimento Cliente**
   - Input: `{"nome":"Test","cognome":"Blocco","email":"test@test.it"}`
2. Ma **prima** di avviarla, modifica manualmente il file
   `Scribe.DemoErp/Pages/Clienti/Nuovo.cshtml`:
   cambia `id="btn-salva-cliente"` in `id="btn-salva"` (simula un aggiornamento del layout)
3. Avvia l'operazione → l'agente si **blocca** perché non trova il pulsante
4. Nel dashboard Scribe vedrai il codice blocco `0001-001`
5. Se SMTP è configurato, arriva la mail di alert automatica
6. *"L'agente ha rilevato il mismatch e lo ha segnalato, senza interrompere le operazioni successive"*

---

## Dati demo pre-caricati nel GestERP

| Clienti | Ordini |
|---------|--------|
| Luca Bianchi | ORD-0001 (Confermato) |
| Giulia Ferrari | ORD-0002 (In Lavorazione) |
| Marco Esposito | |

---

## Porte utilizzate

| Servizio | Porta | URL |
|----------|-------|-----|
| GestERP Demo | 5050 | http://localhost:5050 |
| Scribe Control App | 5001 | http://localhost:5001 |
| Scribe API (Swagger) | 5001 | http://localhost:5001/swagger |
