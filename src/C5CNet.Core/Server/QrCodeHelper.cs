using QRCoder;

namespace C5CNet.Core.Server;

/// <summary>
/// Generates offline inline SVG QR codes with zero external network calls.
/// </summary>
public static class QrCodeHelper
{
    /// <summary>
    /// Encodes <paramref name="payload"/> (e.g. a local LAN URL) as an inline <c>&lt;svg&gt;</c> string.
    /// </summary>
    public static string GenerateSvg(string payload, int pixelsPerModule = 4)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(payload);
        if (pixelsPerModule <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(pixelsPerModule), "Pixels per module must be positive.");
        }

        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(payload, QRCodeGenerator.ECCLevel.M);
        using var svg = new SvgQRCode(data);
        var side = pixelsPerModule * data.ModuleMatrix.Count;
        return svg.GetGraphic(
            new System.Drawing.Size(side, side),
            System.Drawing.Color.Black,
            System.Drawing.Color.White,
            drawQuietZones: true,
            sizingMode: SvgQRCode.SizingMode.ViewBoxAttribute);
    }
}
