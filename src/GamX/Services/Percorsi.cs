using System.IO;

namespace GamX.Services;

/// <summary>Percorsi usati dal programma: cartella del programma, dati, cartella utente, backup, registro.</summary>
public static class Percorsi
{
    public static string CartellaProgramma { get; } = AppContext.BaseDirectory;
    public static string CartellaDati { get; private set; } = Path.Combine(AppContext.BaseDirectory, "dati");
    public static string CartellaUtente { get; private set; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GamX");
    public static string CartellaBackup => Path.Combine(CartellaUtente, "backup");
    public static string FileImpostazioni => Path.Combine(CartellaUtente, "impostazioni.json");

    private static string? _registro;
    public static string FileRegistro => _registro ??= CalcolaRegistro();

    public static string FileVersione => Path.Combine(CartellaDati, "versione.json");
    public static string Pacchetto => Path.Combine(CartellaDati, "traduzione-italiana-poe2-v1.0.zip");

    /// <summary>Cartella dei dati alternativa (usata nelle prove con --dati).</summary>
    public static void ImpostaCartellaDati(string cartella) => CartellaDati = cartella;

    /// <summary>Cartella utente alternativa (usata nelle prove automatiche).</summary>
    public static void ImpostaCartellaUtente(string cartella) => CartellaUtente = cartella;

    private static string CalcolaRegistro()
    {
        try
        {
            var inProgramma = Path.Combine(CartellaProgramma, "registro.txt");
            using (new FileStream(inProgramma, FileMode.Append, FileAccess.Write, FileShare.ReadWrite)) { }
            return inProgramma;
        }
        catch
        {
            try { Directory.CreateDirectory(CartellaUtente); } catch { }
            return Path.Combine(CartellaUtente, "registro.txt");
        }
    }
}
