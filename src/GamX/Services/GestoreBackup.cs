using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GamX.Services;

public sealed class InfoBackup
{
    [JsonPropertyName("percorso_indice")] public string PercorsoIndice { get; set; } = "";
    [JsonPropertyName("build")] public string? BuildId { get; set; }
    [JsonPropertyName("data")] public string Data { get; set; } = "";
    [JsonPropertyName("dimensione")] public long Dimensione { get; set; }
    [JsonPropertyName("sha256")] public string Sha256 { get; set; } = "";
}

/// <summary>
/// Copia di sicurezza dell'indice originale (_.index.bin / Content.ggpk) fatta prima di applicare la traduzione.
/// Sta in %LOCALAPPDATA%\GamX\backup: serve per "Rimuovi traduzione".
/// </summary>
public static class GestoreBackup
{
    private static string FileInfo => Path.Combine(Percorsi.CartellaBackup, "backup.json");
    private static string FileCopia => Path.Combine(Percorsi.CartellaBackup, "indice.bak");

    public static InfoBackup? LeggiInfo()
    {
        try
        {
            if (!File.Exists(FileInfo) || !File.Exists(FileCopia)) return null;
            return JsonSerializer.Deserialize<InfoBackup>(File.ReadAllText(FileInfo));
        }
        catch { return null; }
    }

    /// <summary>Crea (o sovrascrive) la copia di sicurezza dell'indice attuale.</summary>
    public static InfoBackup Crea(GiocoInstallato gioco)
    {
        Directory.CreateDirectory(Percorsi.CartellaBackup);
        var tmp = FileCopia + ".tmp";
        File.Copy(gioco.PercorsoIndice, tmp, overwrite: true);
        string sha;
        using (var fs = File.OpenRead(tmp))
            sha = Convert.ToHexString(SHA256.HashData(fs)).ToLowerInvariant();
        var info = new InfoBackup
        {
            PercorsoIndice = gioco.PercorsoIndice,
            BuildId = gioco.BuildId,
            Data = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            Dimensione = new FileInfo(tmp).Length,
            Sha256 = sha
        };
        File.Move(tmp, FileCopia, overwrite: true);
        File.WriteAllText(FileInfo, JsonSerializer.Serialize(info, new JsonSerializerOptions { WriteIndented = true }));
        return info;
    }

    /// <summary>Vero se il backup esiste, è integro e appartiene a questa installazione (stessa build).</summary>
    public static bool Valido(GiocoInstallato gioco)
    {
        var info = LeggiInfo();
        if (info == null) return false;
        if (!string.Equals(info.PercorsoIndice, gioco.PercorsoIndice, StringComparison.OrdinalIgnoreCase)) return false;
        if (gioco.Tipo == TipoGioco.Steam && !string.IsNullOrEmpty(info.BuildId) && !string.IsNullOrEmpty(gioco.BuildId)
            && info.BuildId != gioco.BuildId) return false;
        try
        {
            var fi = new FileInfo(FileCopia);
            if (fi.Length != info.Dimensione) return false;
            using var fs = File.OpenRead(FileCopia);
            var sha = Convert.ToHexString(SHA256.HashData(fs)).ToLowerInvariant();
            return sha == info.Sha256;
        }
        catch { return false; }
    }

    /// <summary>Rimette l'indice originale al suo posto e toglie i bundle della traduzione.</summary>
    public static void Ripristina(GiocoInstallato gioco)
    {
        File.Copy(FileCopia, gioco.PercorsoIndice, overwrite: true);
        EliminaCartellaPatch(gioco);
        Elimina();
    }

    public static void EliminaCartellaPatch(GiocoInstallato gioco)
    {
        if (gioco.Tipo == TipoGioco.Steam && !string.IsNullOrEmpty(gioco.CartellaBundles))
        {
            var dir = Path.Combine(gioco.CartellaBundles, "LibGGPK3");
            if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
        }
    }

    public static void Elimina()
    {
        try { if (File.Exists(FileCopia)) File.Delete(FileCopia); } catch { }
        try { if (File.Exists(FileInfo)) File.Delete(FileInfo); } catch { }
    }
}
