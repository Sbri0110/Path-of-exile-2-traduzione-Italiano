using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace GamX.Services;

/// <summary>Trova Path of Exile 2: Steam (registry + libraryfolders.vdf + appmanifest) oppure client standalone.</summary>
public static class RilevatoreGioco
{
    private const string AppId = "2694490";

    public static GiocoInstallato? Cerca() => DaSteam() ?? DaStandalone();

    /// <summary>Costruisce l'installazione dal file scelto a mano (_.index.bin oppure Content.ggpk).</summary>
    public static GiocoInstallato? DaPercorso(string? percorso)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(percorso) || !File.Exists(percorso)) return null;
            var nome = Path.GetFileName(percorso).ToLowerInvariant();
            if (nome == "_.index.bin")
            {
                var bundles = Path.GetDirectoryName(percorso)!;
                var giocoDir = Path.GetDirectoryName(bundles)!;
                return new GiocoInstallato
                {
                    Tipo = TipoGioco.Steam,
                    CartellaGioco = giocoDir,
                    PercorsoIndice = percorso,
                    CartellaBundles = bundles,
                    BuildId = LeggiBuild(giocoDir)
                };
            }
            if (nome == "content.ggpk")
            {
                var dir = Path.GetDirectoryName(percorso)!;
                return new GiocoInstallato
                {
                    Tipo = TipoGioco.Standalone,
                    CartellaGioco = dir,
                    PercorsoIndice = percorso
                };
            }
        }
        catch { }
        return null;
    }

    private static GiocoInstallato? DaSteam()
    {
        foreach (var libreria in LibrerieSteam())
        {
            var manifest = Path.Combine(libreria, "steamapps", $"appmanifest_{AppId}.acf");
            if (!File.Exists(manifest)) continue;
            string testo;
            try { testo = File.ReadAllText(manifest); } catch { continue; }
            var installDir = Match(testo, "\"installdir\"\\s+\"([^\"]+)\"");
            if (installDir == null) continue;
            var giocoDir = Path.Combine(libreria, "steamapps", "common", installDir);
            var bundles = Path.Combine(giocoDir, "Bundles2");
            var indice = Path.Combine(bundles, "_.index.bin");
            if (!File.Exists(indice)) continue;
            return new GiocoInstallato
            {
                Tipo = TipoGioco.Steam,
                CartellaGioco = giocoDir,
                PercorsoIndice = indice,
                CartellaBundles = bundles,
                BuildId = Match(testo, "\"buildid\"\\s+\"(\\d+)\"")
            };
        }
        return null;
    }

    /// <summary>Legge il buildid di Steam dall'appmanifest (cartella gioco = ...\steamapps\common\Path of Exile 2).</summary>
    public static string? LeggiBuild(string cartellaGioco)
    {
        try
        {
            var common = Path.GetDirectoryName(cartellaGioco);
            var steamapps = common != null ? Path.GetDirectoryName(common) : null;
            if (steamapps == null) return null;
            var manifest = Path.Combine(steamapps, $"appmanifest_{AppId}.acf");
            if (!File.Exists(manifest)) return null;
            return Match(File.ReadAllText(manifest), "\"buildid\"\\s+\"(\\d+)\"");
        }
        catch { return null; }
    }

    private static IEnumerable<string> LibrerieSteam()
    {
        var viste = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string? steamPath = null;
        try { steamPath = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string; } catch { }
        if (string.IsNullOrEmpty(steamPath))
        {
            try { steamPath = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath", null) as string; } catch { }
        }
        if (string.IsNullOrEmpty(steamPath)) steamPath = @"C:\Program Files (x86)\Steam";
        steamPath = steamPath.Replace('/', '\\');
        if (viste.Add(steamPath)) yield return steamPath;

        var vdf = Path.Combine(steamPath, "steamapps", "libraryfolders.vdf");
        if (!File.Exists(vdf)) yield break;
        string testo;
        try { testo = File.ReadAllText(vdf); } catch { yield break; }
        foreach (Match m in Regex.Matches(testo, "\"path\"\\s+\"([^\"]+)\""))
        {
            var p = m.Groups[1].Value.Replace(@"\\", @"\");
            if (viste.Add(p)) yield return p;
        }
    }

    private static GiocoInstallato? DaStandalone()
    {
        var candidati = new[]
        {
            @"C:\Program Files (x86)\Grinding Gear Games\Path of Exile 2\Content.ggpk",
            @"C:\Program Files\Grinding Gear Games\Path of Exile 2\Content.ggpk",
        };
        foreach (var c in candidati)
            if (File.Exists(c)) return DaPercorso(c);
        return null;
    }

    // Nomi esatti dei processi del gioco (NON prefisso: il programma stesso si chiama PathOfExile2TraduzioneItaliana.exe!)
    private static readonly HashSet<string> ProcessiGioco = new(StringComparer.OrdinalIgnoreCase)
    {
        "PathOfExile", "PathOfExile_x64", "PathOfExileSteam", "PathOfExile_x64Steam"
    };

    /// <summary>Vero se un processo di Path of Exile 2 è in esecuzione.</summary>
    public static bool GiocoInEsecuzione()
    {
        try
        {
            foreach (var p in Process.GetProcesses())
            {
                try
                {
                    if (p.Id != Environment.ProcessId && ProcessiGioco.Contains(p.ProcessName)) return true;
                }
                catch { }
                finally { p.Dispose(); }
            }
        }
        catch { }
        return false;
    }

    private static string? Match(string testo, string regex)
    {
        var m = Regex.Match(testo, regex, RegexOptions.IgnoreCase);
        return m.Success ? m.Groups[1].Value : null;
    }
}
