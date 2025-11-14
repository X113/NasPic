namespace NasPic.Options;

public class UploadSettings
{
    public string StorageRoot { get; set; } = "wwwroot/uploads";
    public int MaxFileSizeMb { get; set; } = 25;
    public string NasPrefix { get; set; } = "Nas";
    public List<string> AllowedExtensions { get; set; } = new()
    {
        ".jpg",
        ".jpeg",
        ".png",
        ".gif",
        ".bmp",
        ".webp",
        ".pdf",
        ".doc",
        ".docx",
        ".ppt",
        ".pptx",
        ".txt",
        ".zip"
    };
}
