using System.Text.RegularExpressions;

namespace ZevnShell;

/// <summary>
/// Penyaringan tingkat log pada teks yang sudah dibersihkan dari kode warna.
/// Batas kata penting supaya kata biasa seperti "warna" atau "errors" tidak ikut
/// dianggap sebagai baris WARN/ERROR.
/// </summary>
internal static class LogFilter
{
    private static readonly Regex ErrorToken = new(@"\b(?:ERROR|FATAL)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex WarnToken = new(@"\bWARN(?:ING)?\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>ERROR juga menangkap FATAL; WARN menangkap WARNING.</summary>
    public static bool HasLevel(string plain, string level) =>
        (level == "ERROR" ? ErrorToken : WarnToken).IsMatch(plain);
}
