namespace NasPic.Models;

public class UploadRecord
{
    public int Id { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string StoredFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public DateTimeOffset UploadedAtUtc { get; set; }
    public string RelativeUrl { get; set; } = string.Empty;
}
