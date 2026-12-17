using System.IO;
using System.IO.Compression;
using System.Text.Json;

namespace GamX.Services;

/// <summary>Applica la traduzione ai file del gioco e controlla se è già applicata.</summary>
public static class MotorePatch
{
    /// <summary>Vero se la traduzione risulta applicata all'installazione indicata.</summary>
    public static bool TraduzioneApplicata(GiocoInstallato gioco)
    {
        if (gioco.Tipo == TipoGioco.Steam)
            return IndiceContiene(gioco.PercorsoIndice, "LibGGPK3/"u8.ToArray());

        // standalone: segnale scritto da GamX dopo l'applicazione
        try
        {
            var segnale = Path.Combine(Percorsi.CartellaUtente, "standalone.json");
            if (!File.Exists(segnale)) return false;
            using var doc = JsonDocument.Parse(File.ReadAllText(segnale));
            var percorso = doc.RootElement.GetProperty("percorso").GetString();
            var data = doc.RootElement.GetProperty("data").GetDateTime();
            return string.Equals(percorso, gioco.PercorsoIndice, StringComparison.OrdinalIgnoreCase)
                   && File.Exists(gioco.PercorsoIndice)
                   && File.GetLastWriteTime(gioco.PercorsoIndice) >= data.AddSeconds(-2);
        }
        catch { return false; }
    }

    private static bool IndiceContiene(string percorso, byte[] ago)
    {
        try
        {
            using var fs = new FileStream(percorso, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1 << 20);
            var buffer = new byte[1 << 20];
            int letto;
            int riporto = ago.Length - 1;
            while ((letto = fs.Read(buffer, 0, buffer.Length)) > 0)
            {
                int limite = letto - ago.Length;
                for (int i = 0; i <= limite; i++)
                {
                    int j = 0;
                    while (j < ago.Length && buffer[i + j] == ago[j]) j++;
                    if (j == ago.Length) return true;
                }
                if (letto < buffer.Length) break;
                fs.Seek(-riporto, SeekOrigin.Current);
            }
            return false;
        }
        catch { return false; }
    }

    /// <summary>Applica il pacchetto zip alla installazione. Restituisce il numero di file sostituiti.</summary>
    public static int Applica(GiocoInstallato gioco, string percorsoZip, Action<int>? progresso = null)
    {
        if (!File.Exists(percorsoZip)) throw new FileNotFoundException("Pacchetto di traduzione non trovato", percorsoZip);
        return gioco.Tipo == TipoGioco.Steam
            ? ApplicaBundles(gioco, percorsoZip, progresso)
            : ApplicaGgpk(gioco, percorsoZip, progresso);
    }

    private static int ApplicaBundles(GiocoInstallato gioco, string percorsoZip, Action<int>? progresso)
    {
        using var indice = new LibBundle3.Index(gioco.PercorsoIndice, false, new LibBundle3.DriveBundleFactory(gioco.CartellaBundles!));
        indice.ParsePaths();
        using var zip = ZipFile.OpenRead(percorsoZip);
        int contati = 0;
        int sostituiti = LibBundle3.Index.Replace(indice, zip.Entries, (record, percorso) =>
        {
            contati++;
            progresso?.Invoke(contati);
            return false;
        }, true);
        return sostituiti;
    }

    private static int ApplicaGgpk(GiocoInstallato gioco, string percorsoZip, Action<int>? progresso)
    {
        using var ggpk = new LibGGPK3.GGPK(gioco.PercorsoIndice);
        using var zip = ZipFile.OpenRead(percorsoZip);
        int contati = 0;
        int sostituiti = LibGGPK3.GGPK.Replace(ggpk.Root, zip.Entries, (record, percorso, aggiunto) =>
        {
            contati++;
            progresso?.Invoke(contati);
            return false;
        }, false);
        try { ggpk.RenewHashes(); } catch { }
        return sostituiti;
    }

    public static void SegnaStandalone(GiocoInstallato gioco, bool applicata)
    {
        try
        {
            var segnale = Path.Combine(Percorsi.CartellaUtente, "standalone.json");
            if (applicata)
            {
                Directory.CreateDirectory(Percorsi.CartellaUtente);
                var json = "{\"percorso\":" + JsonSerializer.Serialize(gioco.PercorsoIndice) + ",\"data\":\"" + DateTime.Now.ToString("O") + "\"}";
                File.WriteAllText(segnale, json);
            }
            else if (File.Exists(segnale)) File.Delete(segnale);
        }
        catch { }
    }
}
