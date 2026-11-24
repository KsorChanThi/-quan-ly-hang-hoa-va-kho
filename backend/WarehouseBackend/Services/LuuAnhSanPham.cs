using SkiaSharp;
using System.Text.RegularExpressions;
using WarehouseBackend.Interfaces;

namespace WarehouseBackend.Services;

public sealed class LuuAnhSanPham(
    IConfiguration configuration, IWebHostEnvironment environment, ILogger<LuuAnhSanPham> logger) : ILuuAnhSanPham
{
    public const int KichThuocToiDa = 5 * 1024 * 1024;
    private const int SoPixelToiDa = 16_000_000;
    private static readonly Regex _maAnhHopLe = new(@"\A[0-9a-f]{32}\.(jpg|png|webp)\z", RegexOptions.CultureInvariant);
    private readonly string _thuMuc = Path.GetFullPath(
        configuration["SanPhamAnh:ThuMuc"] ?? "App_Data/AnhSanPham", environment.ContentRootPath);

    public async Task<string?> LuuAsync(Stream duLieu, long kichThuoc)
    {
        if (kichThuoc is <= 0 or > KichThuocToiDa) return null;

        try
        {
            var mang = new byte[(int)kichThuoc];
            await duLieu.ReadExactlyAsync(mang);
            if (duLieu.ReadByte() != -1) return null;
            using var nguon = new MemoryStream(mang, writable: false);

            // Nhận diện theo nội dung và giới hạn số pixel trước khi giải mã.
            using var codec = SKCodec.Create(nguon);
            if (codec is null) return null;
            var duoi = codec.EncodedFormat switch
            {
                SKEncodedImageFormat.Jpeg => ".jpg",
                SKEncodedImageFormat.Png => ".png",
                SKEncodedImageFormat.Webp => ".webp",
                _ => null
            };
            if (duoi is null || (long)codec.Info.Width * codec.Info.Height > SoPixelToiDa)
                return null;

            var thongTin = new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Rgba8888, SKAlphaType.Premul);
            using var bitmap = new SKBitmap(thongTin);
            if (codec.GetPixels(thongTin, bitmap.GetPixels()) != SKCodecResult.Success)
                return null;

            // Mã hóa lại pixel đã giải mã, bỏ metadata và nội dung nối sau ảnh.
            using var anh = SKImage.FromBitmap(bitmap);
            using var anhMaHoa = anh.Encode(codec.EncodedFormat, 90);
            if (anhMaHoa is null) return null;
            var maAnh = Guid.NewGuid().ToString("N") + duoi;
            Directory.CreateDirectory(_thuMuc);
            var duongDan = Path.Combine(_thuMuc, maAnh);
            var daTao = false;
            try
            {
                await using var dich = new FileStream(duongDan, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                    bufferSize: 81920, useAsync: true);
                daTao = true;
                using var duLieuAnh = anhMaHoa.AsStream();
                await duLieuAnh.CopyToAsync(dich);
                return maAnh;
            }
            catch
            {
                if (daTao) Xoa(maAnh);
                throw;
            }
        }
        catch (EndOfStreamException)
        {
            return null;
        }
    }

    public AnhSanPham? Mo(string maAnh)
    {
        if (!_maAnhHopLe.IsMatch(maAnh)) return null;
        try
        {
            var duLieu = new FileStream(Path.Combine(_thuMuc, maAnh), FileMode.Open, FileAccess.Read,
                FileShare.Read | FileShare.Delete, bufferSize: 81920, useAsync: true);
            var noiDung = Path.GetExtension(maAnh) switch
            {
                ".jpg" => "image/jpeg",
                ".png" => "image/png",
                _ => "image/webp"
            };
            return new(duLieu, noiDung);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
    }

    public void Xoa(string maAnh)
    {
        if (!_maAnhHopLe.IsMatch(maAnh)) return;
        try
        {
            File.Delete(Path.Combine(_thuMuc, maAnh));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Lỗi thu gom không làm hỏng cập nhật đã commit trong database.
            logger.LogWarning(ex, "Không dọn được ảnh sản phẩm {MaAnh}.", maAnh);
        }
    }
}
