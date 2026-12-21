using QRCoder;

namespace DACN_HTQL.Helpers;

/// <summary>
/// Tạo ảnh mã QR PNG dạng Base64 Data URI từ phía máy chủ (không phụ thuộc CDN).
/// </summary>
public static class QrCodeHelper
{
    public static string GeneratePngDataUri(string content, int pixelsPerModule = 8)
    {
        if (string.IsNullOrWhiteSpace(content))
            return string.Empty;

        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(content, QRCodeGenerator.ECCLevel.Q);
        using var qrCode = new PngByteQRCode(data);
        byte[] pngBytes = qrCode.GetGraphic(pixelsPerModule, drawQuietZones: true);
        return $"data:image/png;base64,{Convert.ToBase64String(pngBytes)}";
    }
}
