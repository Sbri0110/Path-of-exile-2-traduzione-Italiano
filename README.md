# GamX — Path of Exile 2 Traduzione Italiana

> **Progetto sviluppato con l'aiuto dell'intelligenza artificiale.** Codice e traduzione sono realizzati in collaborazione con un'IA.

**GamX** è il programma per Windows che mette — e toglie — la traduzione italiana di Path of Exile 2 nei file del gioco, con un'interfaccia a tema.

![Schermata di GamX](docs/schermata.png)

> ⚠️ **Avvertenza.** Progetto amatoriale non ufficiale, non affiliato né approvato da Grinding Gear Games. Path of Exile 2 richiede una connessione permanente: modificare i file del client viola i Termini di servizio di GGG e avviene a proprio rischio e pericolo.

## Cosa fa

- **Trova il gioco** da solo: Steam (librerie di Steam) o client standalone (`Content.ggpk`), con scelta manuale come riserva
- **Controlla la build** del gioco e avvisa se non è tra quelle verificate
- **Applica la traduzione** (1.136 file) in pochi secondi, creando prima una copia di sicurezza dell'indice originale
- **Rimuove la traduzione** rimettendo i file originali (spagnolo); se la copia non c'è, apre la Verifica integrità di Steam
- **Controlla gli aggiornamenti** su GitHub Releases
- **Registro** delle operazioni in `registro.txt`

## Come si usa

1. Scarica `PathOfExile2TraduzioneItaliana-v1.1.7.zip` dall'ultima [Release](../../releases) ed estrailo dove vuoi.
2. Chiudi il gioco e avvia `PathOfExile2TraduzioneItaliana.exe`. Se Windows SmartScreen avvisa che il programma viene da internet, premi «Ulteriori informazioni» → «Esegui comunque».
3. Al primo avvio leggi l'avviso, spunta «Ho letto e accetto» e premi **Continua**.
4. Controlla il gioco trovato: se non è quello giusto, usa «Cambia cartella…» e indica `Bundles2\_.index.bin` (Steam) oppure `Content.ggpk` (client standalone).
5. Premi **Applica traduzione**: in pochi secondi compare «Fatto: 1136 file sostituiti».
6. Avvia il gioco, apri le opzioni e scegli la lingua **Español**: al suo posto leggerai l'italiano.

![Avviso al primo avvio](docs/avviso.png)

### Dopo un aggiornamento del gioco

Steam riscrive i file del gioco e la traduzione si spegne: riapri GamX e premi di nuovo **Applica traduzione**. Se il gioco è passato a un build nuovo, **Controlla aggiornamenti** ti dice se c'è una versione della traduzione pronta.

### Per togliere la traduzione

Premi **Rimuovi traduzione**: GamX rimette l'indice originale salvato prima di applicare. Se la copia di sicurezza non c'è (traduzione applicata prima di GamX, oppure gioco aggiornato), GamX propone di aprire la «Verifica integrità dei file» di Steam.

Se il gioco è in esecuzione, GamX lo segnala e aspetta: chiudi Path of Exile 2 per applicare o rimuovere.

![Gioco in esecuzione](docs/esecuzione.png)

## La traduzione

- **Edizione Completa**: interfaccia, missioni, dialoghi, abilità, descrizioni, oggetti, negozio e altro — circa il 99% del testo del gioco
- Restano in inglese, di proposito, i nomi di oggetti, gemme e valute (servono per trade e ricerca)
- Base: traduzione italiana v43b del **13/12/2026** di **Dungeon Raiders** e **ReVoGaming**, completata e aggiornata al build **1.0.0c** (17/12/2026)
- I nomi di mostri, boss e modificatori restano in spagnolo, come nel gioco originale (evitano crash in alcune aree)
- Build verificate: `27434897`, `27464856`, `27491293`, `27643583`

## Requisiti

- Windows 10/11 a 64 bit
- Path of Exile 2 (Steam o client standalone)
- Non serve installare .NET o altro: il programma è un unico eseguibile

## Feedback, proposte e idee

Entra nel server Discord di **GamX**: **<https://discord.gg/3DdP8Qsfdd>**

Lì puoi segnalare frasi da correggere, proporre miglioramenti e seguire gli aggiornamenti. Per i problemi del programma allega `registro.txt` (nella cartella di GamX) oppure `diagnostica.txt`, che si crea con:

```
PathOfExile2TraduzioneItaliana.exe --diagnostica
```

## Crediti e licenze

- Programma: [Sbri0110](https://github.com/Sbri0110) — [GNU AGPL-3.0](LICENSE)
- Archivi del gioco: [LibGGPK3](https://github.com/aianlinb/LibGGPK3) v2.7.5 di aianlinb — AGPL-3.0
- Traduzione: staff di **Dungeon Raiders** + **ReVoGaming** (v43b), completata e aggiornata da Sbri
- Caratteri: Cinzel e Atkinson Hyperlegible — SIL OFL

## Compilare dai sorgenti

```
dotnet publish src/GamX/GamX.csproj -c Release -o dist/publish
```
