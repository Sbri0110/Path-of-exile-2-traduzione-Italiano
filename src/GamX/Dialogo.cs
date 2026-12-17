using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace GamX;

/// <summary>Finestrella di conferma / avviso in tema GamX (al posto del MessageBox di sistema).</summary>
public static class Dialogo
{
    public static bool Conferma(Window owner, string titolo, string messaggio, string testoOk, string testoAnnulla, bool pericolo = false)
        => Mostra(owner, titolo, messaggio, testoOk, testoAnnulla) == true;

    public static void Info(Window owner, string titolo, string messaggio)
        => Mostra(owner, titolo, messaggio, "Chiudi", null);

    private static bool? Mostra(Window owner, string titolo, string messaggio, string testoOk, string? testoAnnulla)
    {
        bool? risultato = null;

        var finestra = new Window
        {
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Background = Brushes.Transparent,
            ResizeMode = ResizeMode.NoResize,
            SizeToContent = SizeToContent.Height,
            Width = 540,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = owner,
            ShowInTaskbar = false,
            Topmost = true,
            UseLayoutRounding = true
        };
        TextOptions.SetTextFormattingMode(finestra, TextFormattingMode.Display);

        var cornice = new Border
        {
            Margin = new Thickness(14),
            CornerRadius = new CornerRadius(12),
            Background = new SolidColorBrush(Color.FromRgb(0x14, 0x10, 0x0B)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(0x7A, 0x5F, 0x2C)),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(28, 22, 28, 20),
            Effect = new DropShadowEffect { BlurRadius = 26, ShadowDepth = 0, Opacity = 0.7, Color = Colors.Black }
        };

        var pila = new StackPanel();
        cornice.Child = pila;
        finestra.Content = cornice;

        pila.Children.Add(new TextBlock
        {
            Text = titolo,
            FontFamily = (FontFamily)Application.Current.FindResource("FontTitoli"),
            FontWeight = FontWeights.Bold,
            FontSize = 19,
            Foreground = (Brush)Application.Current.FindResource("TestoOro"),
            Margin = new Thickness(0, 0, 0, 10)
        });
        pila.Children.Add(new TextBlock
        {
            Text = messaggio,
            FontFamily = (FontFamily)Application.Current.FindResource("FontTesto"),
            FontSize = 13.5,
            Foreground = (Brush)Application.Current.FindResource("Testo"),
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 19.5
        });

        var bottoni = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 20, 0, 0)
        };
        pila.Children.Add(bottoni);

        Button Crea(string testo, string stile)
        {
            return new Button
            {
                Content = testo,
                Style = (Style)Application.Current.FindResource(stile),
                MinWidth = 112,
                Height = 40,
                Margin = new Thickness(8, 0, 0, 0),
                IsTabStop = true
            };
        }

        if (testoAnnulla != null)
        {
            var annulla = Crea(testoAnnulla, "BottoneSecondario");
            annulla.IsCancel = true;
            annulla.Click += (_, _) => { risultato = false; finestra.Close(); };
            bottoni.Children.Add(annulla);
        }

        var ok = Crea(testoOk, "BottonePrimario");
        ok.IsDefault = true;
        ok.Click += (_, _) => { risultato = true; finestra.Close(); };
        bottoni.Children.Add(ok);

        finestra.MouseLeftButtonDown += (_, e) =>
        {
            if (e.ButtonState == MouseButtonState.Pressed) { try { finestra.DragMove(); } catch { } }
        };

        finestra.ShowDialog();
        return risultato;
    }
}
