namespace GamX.Services;

public enum TipoGioco
{
    Steam,
    Standalone
}

/// <summary>Un'installazione di Path of Exile 2 trovata sul computer.</summary>
public sealed class GiocoInstallato
{
    public TipoGioco Tipo { get; init; }
    public string CartellaGioco { get; init; } = "";
    public string PercorsoIndice { get; init; } = "";
    public string? CartellaBundles { get; init; }
    public string? BuildId { get; init; }

    public string Etichetta => Tipo == TipoGioco.Steam ? "Steam" : "Client standalone";
    public string NomeCompleto => Tipo == TipoGioco.Steam ? "Path of Exile 2 · Steam" : "Path of Exile 2 · Client standalone";
    public string NomeIndice => Tipo == TipoGioco.Steam ? "_.index.bin" : "Content.ggpk";
}
