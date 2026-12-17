using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using GamX.Services;

namespace GamX;

public partial class MainWindow : Window
{
    private readonly string? _fotoPath;
    private readonly string? _simula;
    private PacchettoInfo _pacchetto = new();
    private Impostazioni _impostazioni = new();
    private GiocoInstallato? _gioco;
    private bool _occupato;
    private bool _applicata;
    private bool _backupValido;
    private bool _inEsecuzione;
    private bool _buildCompatibile = true;
    private string? _messaggioEsito;
    private bool _pronto;
    private int _ultimoProgressoMostrato;

    public MainWindow(string? foto = null, string? simula = null)
    {
        _fotoPath = foto;
        _simula = simula;
        InitializeComponent();
        Loaded += async (_, _) => await AvvioAsync();
    }

    // ==================== AVVIO ====================

    private async Task AvvioAsync()
    {
        try { _pacchetto = PacchettoInfo.Carica(); }
        catch (Exception ex) { Registro.Scrivi("errore caricamento versione.json: " + ex.Message); }
        _impostazioni = Impostazioni.Carica();

        TxtVersione.Text = "V " + _pacchetto.Versione;
        TxtVersioneFooter.Text = $"GamX v{_pacchetto.Versione}";
        TxtStatFile.Text = $"{_pacchetto.NumeroFile:N0} file tradotti";
        TxtStatEdizione.Text = $"Edizione {_pacchetto.Edizione} · {_pacchetto.Data}";
        TxtSottotitolo.Text = $"Path of Exile 2 · edizione {_pacchetto.Edizione} · tutto il gioco in italiano";

        _pronto = true;
        ChkAvviso.IsChecked = _impostazioni.AvvisoAccettato;

        if (_simula != null)
            Simula(_simula);
        else
        {
            if (_fotoPath != null && !_impostazioni.AvvisoAccettato)
            {
                // solo per la foto di collaudo: finge l'avviso accettato, senza salvare nulla
                _pronto = false;
                _impostazioni.AvvisoAccettato = true;
                ChkAvviso.IsChecked = true;
                _pronto = true;
            }
            if (!_impostazioni.AvvisoAccettato) MostraOverlay(true);
            await RilevaAsync();
        }

        if (_fotoPath != null)
        {
            await Task.Delay(1200);
            SalvaFoto(_fotoPath);
            Application.Current.Shutdown();
            return;
        }

        if (_simula == null && _impostazioni.AvvisoAccettato)
            _ = ControlloAggiornamentiSilenziosoAsync();
    }

    /// <summary>Stati finti per le foto di collaudo (--simula).</summary>
    private void Simula(string stato)
    {
        // nelle simulazioni (tranne "avviso") l'avviso si finge già accettato, senza toccare le impostazioni
        if (stato != "avviso")
        {
            _pronto = false;
            _impostazioni.AvvisoAccettato = true;
            ChkAvviso.IsChecked = true;
            _pronto = true;
        }
        var finto = new GiocoInstallato
        {
            Tipo = TipoGioco.Steam,
            CartellaGioco = @"C:\Program Files (x86)\Steam\steamapps\common\Path of Exile 2",
            CartellaBundles = @"C:\Program Files (x86)\Steam\steamapps\common\Path of Exile 2\Bundles2",
            PercorsoIndice = @"C:\Program Files (x86)\Steam\steamapps\common\Path of Exile 2\Bundles2\_.index.bin",
            BuildId = "27464856"
        };
        switch (stato)
        {
            case "nogioco":
                _gioco = null;
                break;
            case "pronto":
                _gioco = finto; _applicata = false; _backupValido = false; _buildCompatibile = true;
                break;
            case "applicata":
                _gioco = finto; _applicata = true; _backupValido = true; _buildCompatibile = true;
                break;
            case "incompatibile":
                _gioco = new GiocoInstallato
                {
                    Tipo = TipoGioco.Steam,
                    CartellaGioco = finto.CartellaGioco,
                    CartellaBundles = finto.CartellaBundles,
                    PercorsoIndice = finto.PercorsoIndice,
                    BuildId = "27500123"
                };
                _applicata = false; _backupValido = false; _buildCompatibile = false;
                break;
            case "errore":
                _gioco = finto; _applicata = false; _backupValido = false; _buildCompatibile = true;
                _messaggioEsito = "Errore durante l'applicazione: accesso negato al file.";
                break;
            case "esecuzione":
                _gioco = finto; _applicata = true; _backupValido = true; _buildCompatibile = true; _inEsecuzione = true;
                break;
            case "avviso":
                _gioco = finto; _applicata = false; _backupValido = true; _buildCompatibile = true;
                break;
        }
        AggiornaInterfaccia();
        if (stato == "avviso") MostraOverlay(true);
    }

    // ==================== RILEVAMENTO ====================

    private async Task RilevaAsync()
    {
        if (_simula != null) return;

        GiocoInstallato? g = null;
        bool applicata = false, backup = false, inEsecuzione = false;
        var manuale = _impostazioni.GiocoManuale;
        await Task.Run(() =>
        {
            g = !string.IsNullOrEmpty(manuale) ? RilevatoreGioco.DaPercorso(manuale) : null;
            g ??= RilevatoreGioco.Cerca();
            if (g != null)
            {
                applicata = MotorePatch.TraduzioneApplicata(g);
                backup = GestoreBackup.Valido(g);
                inEsecuzione = RilevatoreGioco.GiocoInEsecuzione();
            }
        });

        _gioco = g;
        _applicata = applicata;
        _backupValido = backup;
        _inEsecuzione = inEsecuzione;
        _buildCompatibile = _gioco == null || _gioco.Tipo != TipoGioco.Steam || _pacchetto.BuildSupportata(_gioco.BuildId);
        AggiornaInterfaccia();
    }

    private void AggiornaInterfaccia()
    {
        if (!_pronto) return;

        // --- scheda gioco ---
        if (_gioco == null)
        {
            TxtGiocoNome.Text = "Gioco non trovato";
            TxtGiocoPercorso.Text = "Nessuna installazione di Path of Exile 2 rilevata: usa «Cambia cartella…» per indicarla.";
            TxtGiocoPercorso.ToolTip = null;
            TxtGiocoPercorso.Cursor = Cursors.Arrow;
            PillBuild.Visibility = Visibility.Collapsed;
        }
        else
        {
            TxtGiocoNome.Text = _gioco.NomeCompleto;
            TxtGiocoPercorso.Text = _gioco.PercorsoIndice;
            TxtGiocoPercorso.ToolTip = _gioco.PercorsoIndice + "\n(clic per aprire la cartella del gioco)";
            TxtGiocoPercorso.Cursor = Cursors.Hand;
            PillBuild.Visibility = Visibility.Visible;
            if (_gioco.Tipo == TipoGioco.Steam)
                TxtBuild.Text = string.IsNullOrEmpty(_gioco.BuildId) ? "build sconosciuta" : $"build {_gioco.BuildId}";
            else
                TxtBuild.Text = "client standalone";

            if (!_buildCompatibile)
            {
                TxtBuild.Text = $"build {_gioco.BuildId} · non verificata";
                PillBuild.Background = new SolidColorBrush(Color.FromRgb(0x3A, 0x1B, 0x14));
                PillBuild.BorderBrush = new SolidColorBrush(Color.FromRgb(0x8A, 0x3A, 0x2A));
                TxtBuild.Foreground = new SolidColorBrush(Color.FromRgb(0xF0, 0x9A, 0x80));
            }
            else
            {
                PillBuild.Background = new SolidColorBrush(Color.FromRgb(0x1D, 0x17, 0x10));
                PillBuild.BorderBrush = new SolidColorBrush(Color.FromRgb(0x5C, 0x47, 0x26));
                TxtBuild.Foreground = (Brush)FindResource("OroChiaro");
            }
        }

        if (_occupato) return;

        // --- scheda stato ---
        var oro = (Brush)FindResource("Oro");
        var ok = (Brush)FindResource("Ok");
        var attenzione = (Brush)FindResource("Attenzione");
        var tenue = (Brush)FindResource("Tenue");

        string stato;
        Brush colore;
        string dettaglio;
        if (_gioco == null)
        {
            stato = "Gioco non trovato";
            colore = tenue;
            dettaglio = "Path of Exile 2 non è stato trovato in automatico. Indica il file Bundles2\\_.index.bin (Steam) oppure Content.ggpk (client standalone).";
        }
        else if (_inEsecuzione)
        {
            stato = "Gioco in esecuzione";
            colore = attenzione;
            dettaglio = "Chiudi Path of Exile 2 per applicare o rimuovere la traduzione.";
        }
        else if (_applicata)
        {
            stato = "Traduzione applicata";
            colore = ok;
            dettaglio = "Il gioco è in italiano: nelle opzioni scegli la lingua Español per leggerlo.";
            if (!_buildCompatibile)
                dettaglio += $" Attenzione: il gioco è al build {_gioco.BuildId}, la traduzione è verificata sul build {string.Join(" / ", _pacchetto.BuildSupportati)}.";
        }
        else
        {
            stato = "Traduzione non applicata";
            colore = oro;
            dettaglio = "Il gioco mostra lo spagnolo originale. Premi «Applica traduzione» per mettere l'italiano.";
        }
        if (_messaggioEsito != null) dettaglio = _messaggioEsito;

        TxtStato.Text = stato;
        PuntoStato.Fill = colore;
        TxtDettaglio.Text = dettaglio;
        Barra.Value = _applicata ? Barra.Maximum : 0;

        var accettato = _impostazioni.AvvisoAccettato;
        var puoAgire = _gioco != null && !_inEsecuzione && accettato;
        BtnApplica.IsEnabled = puoAgire;
        BtnRimuovi.IsEnabled = puoAgire && (_applicata || _backupValido);
        BtnCambiaCartella.IsEnabled = true;
        BtnRileva.IsEnabled = true;
        ChkAvviso.IsEnabled = true;
        BtnControlla.IsEnabled = true;
    }

    private void ImpostaOccupato(bool occupato, string? testo = null, double valore = 0)
    {
        _occupato = occupato;
        if (!occupato) return;
        TxtStato.Text = testo ?? "Attendere…";
        PuntoStato.Fill = (Brush)FindResource("Attenzione");
        Barra.Value = valore;
        BtnApplica.IsEnabled = false;
        BtnRimuovi.IsEnabled = false;
        BtnCambiaCartella.IsEnabled = false;
        BtnRileva.IsEnabled = false;
        BtnControlla.IsEnabled = false;
        ChkAvviso.IsEnabled = false;
        _ultimoProgressoMostrato = 0;
    }

    // ==================== AZIONI ====================

    private async void BtnApplica_Click(object sender, RoutedEventArgs e)
    {
        if (_gioco == null || _occupato) return;
        if (!_impostazioni.AvvisoAccettato) { MostraOverlay(true); return; }

        if (RilevatoreGioco.GiocoInEsecuzione())
        {
            _inEsecuzione = true;
            _messaggioEsito = null;
            AggiornaInterfaccia();
            return;
        }

        if (!_buildCompatibile)
        {
            var procedi = Dialogo.Conferma(this, "Build non verificata",
                $"La traduzione è verificata sui build {string.Join(" e ", _pacchetto.BuildSupportati)}.\nIl tuo gioco è al build {_gioco.BuildId}.\n\nPotrebbe non funzionare: vuoi applicarla comunque?",
                "Applica comunque", "Annulla");
            if (!procedi) return;
        }

        var gioco = _gioco;
        _messaggioEsito = null;
        ImpostaOccupato(true, "Applicazione in corso…", 0);
        TxtDettaglio.Text = "Preparazione…";
        Registro.Scrivi($"applica: avvio su {gioco.PercorsoIndice} (traduzione {_pacchetto.Versione})");

        try
        {
            var eraApplicata = _applicata;
            var (sostituiti, durata) = await Task.Run(() =>
            {
                var sw = Stopwatch.StartNew();
                if (!eraApplicata)
                {
                    Dispatcher.Invoke(() => TxtDettaglio.Text = "Copia di sicurezza dell'indice originale…");
                    GestoreBackup.Crea(gioco);
                    Registro.Scrivi("applica: copia di sicurezza creata");
                }
                var n = MotorePatch.Applica(gioco, _pacchetto.PercorsoZip, Progresso);
                if (gioco.Tipo == TipoGioco.Standalone) MotorePatch.SegnaStandalone(gioco, true);
                sw.Stop();
                return (n, sw.Elapsed);
            });

            _messaggioEsito = $"Fatto: {sostituiti} file sostituiti in {durata.TotalSeconds:F1} secondi. Scegli la lingua Español nelle opzioni del gioco.";
            Registro.Scrivi($"applica: {sostituiti} file sostituiti in {durata.TotalSeconds:F1} s");
        }
        catch (UnauthorizedAccessException ex)
        {
            Registro.Scrivi("applica: permessi insufficienti: " + ex.Message);
            _messaggioEsito = "Permessi insufficienti: chiudi il gioco e riprova come amministratore.";
            Dialogo.Info(this, "Permessi insufficienti",
                "GamX non ha i permessi per scrivere nella cartella del gioco.\n\nChiudi il gioco, fai clic destro su PathOfExile2TraduzioneItaliana.exe e scegli «Esegui come amministratore».");
        }
        catch (Exception ex)
        {
            Registro.Scrivi("applica: errore: " + ex.Message);
            _messaggioEsito = "Errore durante l'applicazione: " + ex.Message;
            Dialogo.Info(this, "Errore", "Non è stato possibile applicare la traduzione.\n\n" + ex.Message);
        }
        finally
        {
            ImpostaOccupato(false);
            await RilevaAsync();
            RilasciaMemoria();
        }
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    private static extern bool SetProcessWorkingSetSize(IntPtr hProcess, IntPtr min, IntPtr max);

    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    private static extern IntPtr GetCurrentProcess();

    /// <summary>Dopo il patching l'indice (148 MB + percorsi) resta in memoria: lo si restituisce al sistema.</summary>
    private static void RilasciaMemoria()
    {
        try
        {
            var prima = GC.GetTotalMemory(false);
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            var dopo = GC.GetTotalMemory(false);
            try { SetProcessWorkingSetSize(GetCurrentProcess(), new IntPtr(-1), new IntPtr(-1)); } catch { }
            Registro.Scrivi($"memoria: heap {prima / 1048576} MB -> {dopo / 1048576} MB");
        }
        catch { }
    }

    private void Progresso(int fatti)
    {
        if (fatti - _ultimoProgressoMostrato < 6 && fatti != _pacchetto.NumeroFile) return;
        _ultimoProgressoMostrato = fatti;
        Dispatcher.BeginInvoke(() =>
        {
            if (!_occupato) return;
            Barra.Value = Math.Min(100, fatti * 100.0 / Math.Max(1, _pacchetto.NumeroFile));
            TxtDettaglio.Text = $"Sostituzione dei file…  {fatti} / {_pacchetto.NumeroFile}";
        });
    }

    private async void BtnRimuovi_Click(object sender, RoutedEventArgs e)
    {
        if (_gioco == null || _occupato) return;
        if (!_impostazioni.AvvisoAccettato) { MostraOverlay(true); return; }

        if (RilevatoreGioco.GiocoInEsecuzione())
        {
            _inEsecuzione = true;
            _messaggioEsito = null;
            AggiornaInterfaccia();
            return;
        }

        var gioco = _gioco;

        if (_backupValido)
        {
            var conferma = Dialogo.Conferma(this, "Rimuovi traduzione",
                "Rimuovere la traduzione e ripristinare i file originali del gioco (spagnolo)?\n\nLa copia di sicurezza dell'indice verrà usata per tornare indietro.",
                "Rimuovi", "Annulla", pericolo: true);
            if (!conferma) return;

            _messaggioEsito = null;
            ImpostaOccupato(true, "Rimozione in corso…", 0);
            TxtDettaglio.Text = "Ripristino dell'indice originale…";
            Registro.Scrivi($"rimuovi: avvio su {gioco.PercorsoIndice}");

            try
            {
                await Task.Run(() =>
                {
                    GestoreBackup.Ripristina(gioco);
                    if (gioco.Tipo == TipoGioco.Standalone) MotorePatch.SegnaStandalone(gioco, false);
                });
                _messaggioEsito = "Fatto: traduzione rimossa. Il gioco è tornato allo spagnolo originale.";
                Registro.Scrivi("rimuovi: indice originale ripristinato");
            }
            catch (Exception ex)
            {
                Registro.Scrivi("rimuovi: errore: " + ex.Message);
                _messaggioEsito = "Errore durante la rimozione: " + ex.Message;
                Dialogo.Info(this, "Errore", "Non è stato possibile rimuovere la traduzione.\n\n" + ex.Message);
            }
            finally
            {
                ImpostaOccupato(false);
                await RilevaAsync();
                RilasciaMemoria();
            }
            return;
        }

        // niente copia di sicurezza utilizzabile
        if (gioco.Tipo == TipoGioco.Steam)
        {
            var apri = Dialogo.Conferma(this, "Rimuovi traduzione",
                "Non c'è una copia di sicurezza utilizzabile: la traduzione è stata applicata prima di GamX, oppure il gioco è stato aggiornato.\n\nPer tornare allo spagnolo originale: Steam → Path of Exile 2 → Proprietà → File installati → Verifica integrità dei file.\n\nVuoi aprire Steam sulla verifica?",
                "Apri Verifica integrità", "Chiudi");
            if (apri) ApriUrl("steam://validate/2694490");
        }
        else
        {
            Dialogo.Info(this, "Rimuovi traduzione",
                "Non c'è una copia di sicurezza utilizzabile per questo client.\n\nPer tornare allo spagnolo originale, ripara i file del gioco dal launcher.");
        }
    }

    private async void BtnControlla_Click(object sender, RoutedEventArgs e)
    {
        if (_occupato) return;
        TxtAggiornamenti.Text = "Controllo aggiornamenti…";
        BtnControlla.IsEnabled = false;
        try
        {
            var esito = await ControlloAggiornamenti.ControllaAsync(_pacchetto.Versione);
            MostraEsitoAggiornamento(esito, manuale: true);
        }
        finally { BtnControlla.IsEnabled = true; }
    }

    private async Task ControlloAggiornamentiSilenziosoAsync()
    {
        var esito = await ControlloAggiornamenti.ControllaAsync(_pacchetto.Versione);
        MostraEsitoAggiornamento(esito, manuale: false);
    }

    private void MostraEsitoAggiornamento(EsitoAggiornamento esito, bool manuale)
    {
        switch (esito.Esito)
        {
            case EsitoControllo.NuovaVersione:
                TxtAggiornamenti.Text = $"Nuova versione disponibile: v{esito.NuovaVersione}";
                TxtAggiornamenti.Foreground = (Brush)FindResource("OroChiaro");
                if (manuale)
                {
                    var apri = Dialogo.Conferma(this, "Nuova versione disponibile",
                        $"È uscita la versione {esito.NuovaVersione} di GamX.\n\nVuoi aprire la pagina GitHub per scaricarla?",
                        "Apri pagina GitHub", "Chiudi");
                    if (apri && !string.IsNullOrEmpty(esito.Pagina)) ApriUrl(esito.Pagina!);
                }
                break;
            case EsitoControllo.Aggiornato:
                TxtAggiornamenti.Text = $"Sei alla versione più recente (v{_pacchetto.Versione}).";
                TxtAggiornamenti.Foreground = (Brush)FindResource("Tenue");
                break;
            case EsitoControllo.NessunaRelease:
                TxtAggiornamenti.Text = "Nessuna release pubblicata.";
                TxtAggiornamenti.Foreground = (Brush)FindResource("Tenue");
                break;
            default:
                TxtAggiornamenti.Text = "Controllo non riuscito: sei offline?";
                TxtAggiornamenti.Foreground = (Brush)FindResource("Tenue");
                break;
        }
    }

    private async void BtnCambiaCartella_Click(object sender, RoutedEventArgs e)
    {
        if (_occupato) return;
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Scegli il file del gioco",
            Filter = "File del gioco (_.index.bin, Content.ggpk)|*.index.bin;Content.ggpk|Tutti i file (*.*)|*.*",
            CheckFileExists = true
        };
        if (dlg.ShowDialog(this) != true) return;
        var g = RilevatoreGioco.DaPercorso(dlg.FileName);
        if (g == null)
        {
            Dialogo.Info(this, "File non valido",
                "Scegli Bundles2\\_.index.bin (Steam) oppure Content.ggpk (client standalone).");
            return;
        }
        _impostazioni.GiocoManuale = g.PercorsoIndice;
        _impostazioni.Salva();
        _messaggioEsito = null;
        await RilevaAsync();
    }

    private async void BtnRileva_Click(object sender, RoutedEventArgs e)
    {
        if (_occupato) return;
        _impostazioni.GiocoManuale = null;
        _impostazioni.Salva();
        _messaggioEsito = null;
        await RilevaAsync();
    }

    private void Percorso_Click(object sender, MouseButtonEventArgs e)
    {
        if (_gioco == null) return;
        try
        {
            if (Directory.Exists(_gioco.CartellaGioco))
                Process.Start(new ProcessStartInfo("explorer.exe", $"\"{_gioco.CartellaGioco}\"") { UseShellExecute = true });
        }
        catch { }
    }

    private void BtnDiscord_Click(object sender, RoutedEventArgs e) => ApriUrl("https://discord.gg/3DdP8Qsfdd");

    private void BtnRegistro_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!File.Exists(Percorsi.FileRegistro)) File.WriteAllText(Percorsi.FileRegistro, "");
            Process.Start(new ProcessStartInfo(Percorsi.FileRegistro) { UseShellExecute = true });
        }
        catch (Exception ex) { Dialogo.Info(this, "Registro", "Non è stato possibile aprire il registro:\n" + ex.Message); }
    }

    // ==================== AVVISO ====================

    private void MostraOverlay(bool mostra)
    {
        Overlay.Visibility = mostra ? Visibility.Visible : Visibility.Collapsed;
        if (mostra)
        {
            ChkOverlay.IsChecked = false;
            BtnAccetta.IsEnabled = false;
        }
    }

    private void ChkOverlay_Changed(object sender, RoutedEventArgs e)
    {
        BtnAccetta.IsEnabled = ChkOverlay.IsChecked == true;
    }

    private void BtnAccetta_Click(object sender, RoutedEventArgs e)
    {
        _impostazioni.AvvisoAccettato = true;
        _impostazioni.Salva();
        _pronto = false;
        ChkAvviso.IsChecked = true;
        _pronto = true;
        MostraOverlay(false);
        AggiornaInterfaccia();
    }

    private void ChkAvviso_Changed(object sender, RoutedEventArgs e)
    {
        if (!_pronto) return;
        var accettato = ChkAvviso.IsChecked == true;
        if (_impostazioni.AvvisoAccettato != accettato)
        {
            _impostazioni.AvvisoAccettato = accettato;
            _impostazioni.Salva();
            if (!accettato) MostraOverlay(true);
        }
        AggiornaInterfaccia();
    }

    // ==================== FINESTRA ====================

    private void Titolo_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed && e.LeftButton == MouseButtonState.Pressed)
        {
            try { DragMove(); } catch { }
        }
    }

    private void BtnMin_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void BtnChiudi_Click(object sender, RoutedEventArgs e) => Close();

    private void ApriUrl(string url)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
        catch (Exception ex) { Dialogo.Info(this, "Collegamento", "Non è stato possibile aprire il collegamento:\n" + ex.Message); }
    }

    // ==================== FOTO DI COLLAUDO ====================

    private void SalvaFoto(string percorso)
    {
        Radice.UpdateLayout();
        var dpi = VisualTreeHelper.GetDpi(Radice);
        int w = (int)Math.Ceiling(Radice.ActualWidth * dpi.DpiScaleX);
        int h = (int)Math.Ceiling(Radice.ActualHeight * dpi.DpiScaleY);
        var rtb = new RenderTargetBitmap(w, h, dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
        rtb.Render(Radice);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(rtb));
        var dir = Path.GetDirectoryName(percorso);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        using var fs = File.Create(percorso);
        encoder.Save(fs);
    }
}
