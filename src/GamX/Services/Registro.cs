using System.IO;

namespace GamX.Services;

/// <summary>Registro delle operazioni (registro.txt accanto al programma, o nella cartella utente se non scrivibile).</summary>
public static class Registro
{
    private static readonly object Lucchetto = new();

    public static void Scrivi(string messaggio)
    {
        try
        {
            lock (Lucchetto)
                File.AppendAllText(Percorsi.FileRegistro, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {messaggio}{Environment.NewLine}");
        }
        catch { }
    }
}
