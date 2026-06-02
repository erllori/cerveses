using ZXing.Net.Maui;
using ZXing.Net.Maui.Controls;

namespace AppCerveses;

/// <summary>
/// Pàgina nativa MAUI amb la càmera per llegir un codi de barres.
/// Es mostra modalment des de <see cref="Services.MauiBarcodeScanner"/> i
/// completa <see cref="ResultTask"/> amb el codi llegit (o null si es cancel·la).
/// </summary>
public class ScanPage : ContentPage
{
    private readonly TaskCompletionSource<string?> _tcs = new();
    private readonly CameraBarcodeReaderView _reader;

    public Task<string?> ResultTask => _tcs.Task;

    public ScanPage()
    {
        Title = "Escaneja el codi de barres";

        _reader = new CameraBarcodeReaderView
        {
            Options = new BarcodeReaderOptions
            {
                Formats = BarcodeFormats.OneDimensional,
                AutoRotate = true,
                Multiple = false,
            },
        };
        _reader.BarcodesDetected += OnBarcodesDetected;

        var cancel = new Button
        {
            Text = "Cancel·lar",
            Margin = 24,
            VerticalOptions = LayoutOptions.End,
            HorizontalOptions = LayoutOptions.Center,
        };
        cancel.Clicked += (_, _) => _tcs.TrySetResult(null);

        Content = new Grid
        {
            Children = { _reader, cancel },
        };
    }

    private void OnBarcodesDetected(object? sender, BarcodeDetectionEventArgs e)
    {
        var code = e.Results?.FirstOrDefault()?.Value;
        if (string.IsNullOrWhiteSpace(code)) return;

        _reader.IsDetecting = false;
        MainThread.BeginInvokeOnMainThread(() => _tcs.TrySetResult(code));
    }
}
