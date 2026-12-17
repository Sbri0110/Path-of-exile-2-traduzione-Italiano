using System.IO;
using System.Security.Cryptography;
using System.Windows;
using GamX.Services;

namespace GamX;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        string? foto = null, simula = null, dati = null;
        bool diagnostica = false;
        for (int i = 0; i < e.Args.Length; i++)
        {
            switch (e.Args[i])
            {
                case "--foto" when i + 1 < e.Args.Length: foto = e.Args[++i]; break;
                case "--simula" when i + 1 < e.Args.Length: simula = e.Args[++i]; break;
                case "--dati" when i + 1 < e.Args.Length: dati = e.Args[++i]; break;
                case "--diagnostica": diagnostica = true; break;
            }
        }
        if (!string.IsNullOrEmpty(dati)) Percorsi.ImpostaCartellaDati(dati!);

        if (diagnostica)
        {
            EseguiDiagnostica();
            Shutdown();
            return;
        }

        var finestra = new MainWindow(foto, simula);
        MainWindow = finestra;
        finestra.Show();
    }

    /// <summary>Autodiagnosi (--diagnostica): scrive diagnostica.txt con stato di pacchetto, gioco e motore.</summary>
    private static void EseguiDiagnostica()
    {
        var righe = new List<string> { "GamX - diagnostica", $"data: {DateTime.Now:yyyy-MM-dd HH:mm:ss}" };
        void A(string s) => righe.Add(s);

        try
        {
            var p = PacchettoInfo.Carica();
            A($"pacchetto: {p.Versione} ({p.Data}) - {p.NumeroFile} file - edizione {p.Edizione}");
            A($"file zip: {p.PercorsoZip} (esiste: {File.Exists(p.PercorsoZip)})");
            if (File.Exists(p.PercorsoZip))
            {
                using var fs = File.OpenRead(p.PercorsoZip);
                var sha = Convert.ToHexString(SHA256.HashData(fs)).ToLowerInvariant();
                A($"sha256 zip: {sha} (atteso {p.Sha256}) - {(sha == p.Sha256 ? "OK" : "DIVERSO")}");
            }
        }
        catch (Exception ex) { A("pacchetto: ERRORE " + ex.Message); }

        var g = RilevatoreGioco.Cerca();
        if (g == null) A("gioco: non trovato");
        else
        {
            A($"gioco: {g.NomeCompleto}");
            A($"indice: {g.PercorsoIndice}");
            A($"build: {g.BuildId ?? "sconosciuta"}");
            A($"traduzione applicata: {MotorePatch.TraduzioneApplicata(g)}");
            A($"backup valido: {GestoreBackup.Valido(g)}");
            A($"gioco in esecuzione: {RilevatoreGioco.GiocoInEsecuzione()}");
            try
            {
                if (g.Tipo == TipoGioco.Steam)
                {
                    using var idx = new LibBundle3.Index(g.PercorsoIndice, false, new LibBundle3.DriveBundleFactory(g.CartellaBundles!));
                    int n = idx.ParsePaths();
                    A($"motore LibBundle3: OK, {n} percorsi letti");
                }
                else A("motore LibBundle3: client standalone (non provato)");
            }
            catch (Exception ex) { A("motore LibBundle3: ERRORE " + ex.Message); }
        }

        var testo = string.Join(Environment.NewLine, righe) + Environment.NewLine;
        var dest = Path.Combine(Percorsi.CartellaProgramma, "diagnostica.txt");
        try { File.WriteAllText(dest, testo); }
        catch
        {
            dest = Path.Combine(Percorsi.CartellaUtente, "diagnostica.txt");
            Directory.CreateDirectory(Percorsi.CartellaUtente);
            File.WriteAllText(dest, testo);
        }
    }
}
