using System.Net;
using System.Net.Http;
using System.Text.Json;

namespace GamX.Services;

public enum EsitoControllo
{
    Aggiornato,
    NuovaVersione,
    NessunaRelease,
    ErroreRete
}

public sealed class EsitoAggiornamento
{
    public EsitoControllo Esito { get; init; }
    public string? NuovaVersione { get; init; }
    public string? Pagina { get; init; }
    public string? Note { get; init; }
}

/// <summary>Controlla su GitHub Releases se c'è una versione nuova di GamX / della traduzione.</summary>
public static class ControlloAggiornamenti
{
    public const string Repository = "Sbri0110/Path-of-exile-2-traduzione-Italiano";

    public static async Task<EsitoAggiornamento> ControllaAsync(string versioneAttuale, CancellationToken ct = default)
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("GamX/" + versioneAttuale);
            http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
            using var resp = await http.GetAsync($"https://api.github.com/repos/{Repository}/releases/latest", ct);
            if (resp.StatusCode == HttpStatusCode.NotFound)
                return new EsitoAggiornamento { Esito = EsitoControllo.NessunaRelease };
            if (!resp.IsSuccessStatusCode)
            {
                Registro.Scrivi($"aggiornamenti: HTTP {(int)resp.StatusCode}");
                return new EsitoAggiornamento { Esito = EsitoControllo.ErroreRete };
            }
            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
            var tag = doc.RootElement.TryGetProperty("tag_name", out var t) ? t.GetString() ?? "" : "";
            var pagina = doc.RootElement.TryGetProperty("html_url", out var h) ? h.GetString() : null;
            var note = doc.RootElement.TryGetProperty("body", out var b) ? b.GetString() : null;
            var ultima = tag.TrimStart('v', 'V');
            if (Version.TryParse(ultima, out var vNuova) && Version.TryParse(versioneAttuale, out var vAttuale) && vNuova > vAttuale)
                return new EsitoAggiornamento { Esito = EsitoControllo.NuovaVersione, NuovaVersione = ultima, Pagina = pagina, Note = note };
            return new EsitoAggiornamento { Esito = EsitoControllo.Aggiornato, NuovaVersione = ultima, Pagina = pagina };
        }
        catch (Exception ex)
        {
            Registro.Scrivi("aggiornamenti: errore " + ex.GetType().Name + ": " + ex.Message
                + (ex.InnerException != null ? " / " + ex.InnerException.Message : ""));
            return new EsitoAggiornamento { Esito = EsitoControllo.ErroreRete };
        }
    }
}
