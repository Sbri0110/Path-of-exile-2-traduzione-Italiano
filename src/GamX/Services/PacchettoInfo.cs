using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GamX.Services;

/// <summary>Dati del pacchetto di traduzione (dati\versione.json).</summary>
public sealed class PacchettoInfo
{
    [JsonPropertyName("nome")] public string Nome { get; set; } = "Traduzione Italiana Path of Exile 2";
    [JsonPropertyName("versione")] public string Versione { get; set; } = "1.0.0";
    [JsonPropertyName("data")] public string Data { get; set; } = "";
    [JsonPropertyName("pacchetto")] public string Pacchetto { get; set; } = "";
    [JsonPropertyName("file")] public int NumeroFile { get; set; }
    [JsonPropertyName("sha256")] public string Sha256 { get; set; } = "";
    [JsonPropertyName("build_supportati")] public List<string> BuildSupportati { get; set; } = new();
    [JsonPropertyName("gioco_del")] public string GiocoDel { get; set; } = "";
    [JsonPropertyName("edizione")] public string Edizione { get; set; } = "Completa";
    [JsonPropertyName("note")] public string Note { get; set; } = "";

    [JsonIgnore] public string PercorsoZip => Path.Combine(Percorsi.CartellaDati, Pacchetto);

    public static PacchettoInfo Carica()
    {
        var testo = File.ReadAllText(Percorsi.FileVersione);
        return JsonSerializer.Deserialize<PacchettoInfo>(testo) ?? throw new InvalidDataException("versione.json non valido");
    }

    public bool BuildSupportata(string? build) => string.IsNullOrEmpty(build) || BuildSupportati.Contains(build);
}
