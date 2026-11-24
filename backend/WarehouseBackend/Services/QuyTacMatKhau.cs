namespace WarehouseBackend.Services;

internal static class QuyTacMatKhau
{
    public static bool HopLe(string matKhau) =>
        matKhau is { Length: >= 8 and <= 128 }
        && matKhau.Any(char.IsUpper)
        && matKhau.Any(char.IsLower)
        && matKhau.Any(char.IsDigit);
}
