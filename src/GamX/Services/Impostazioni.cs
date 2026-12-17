using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GamX.Services;

public sealed class Impostazioni
{
    [JsonPropertyName("avviso_accettato")] public bool AvvisoAccettato { get; set; }
    [JsonPropertyName("gioco_manuale")] public string? GiocoManuale { get; set; }

    private static readonly JsonSerializerOptions Opzioni = new() { WriteIndented = true };

    public static Impostazioni Carica()
    {
        try
        {
            if (File.Exists(Percorsi.FileImpostazioni))
                return JsonSerializer.Deserialize<Impostazioni>(File.ReadAllText(Percorsi.FileImpostazioni)) ?? new();
        }
        catch { }
        return new();
    }

    public void Salva()
    {
        try
        {
            Directory.CreateDirectory(Percorsi.CartellaUtente);
            File.WriteAllText(Percorsi.FileImpostazioni, JsonSerializer.Serialize(this, Opzioni));
        }
        catch { }
    }
}
