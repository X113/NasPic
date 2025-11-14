using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NasPic.Data;
using NasPic.Models;
using NasPic.Options;

namespace NasPic.Pages;

public class IndexModel : PageModel
{
    private readonly ILogger<IndexModel> _logger;
    private readonly NasPicContext _context;
    private readonly IWebHostEnvironment _environment;
    private readonly UploadSettings _settings;

    public IndexModel(
        ILogger<IndexModel> logger,
        NasPicContext context,
        IWebHostEnvironment environment,
        IOptions<UploadSettings> settings)
    {
        _logger = logger;
        _context = context;
        _environment = environment;
        _settings = settings.Value;
    }

    [BindProperty]
    public List<IFormFile>? Files { get; set; }

    public List<UploadRecord> RecentUploads { get; private set; } = new();
    public List<string> UploadErrors { get; private set; } = new();
    public int SuccessfulUploads { get; private set; }
    public UploadSettings CurrentSettings => _settings;

    public async Task OnGetAsync()
    {
        await LoadRecentUploadsAsync();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (Files is null || Files.Count == 0)
        {
            UploadErrors.Add("请至少选择一个文件。");
            await LoadRecentUploadsAsync();
            return Page();
        }

        var allowedExtensions = (_settings.AllowedExtensions ?? new())
            .Select(e => e.StartsWith('.') ? e : $".{e}")
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var storageRoot = ResolveStorageRoot();
        Directory.CreateDirectory(storageRoot);

        foreach (var file in Files.Where(f => f is not null))
        {
            if (_settings.MaxFileSizeMb > 0 && file.Length > _settings.MaxFileSizeMb * 1024L * 1024L)
            {
                UploadErrors.Add($"{file.FileName} 超过 {_settings.MaxFileSizeMb} MB 限制。");
                continue;
            }

            var extension = Path.GetExtension(file.FileName);
            if (allowedExtensions.Count > 0 && !allowedExtensions.Contains(extension))
            {
                UploadErrors.Add($"{file.FileName} 的格式不在允许清单中。");
                continue;
            }

            var safeName = GenerateFileName(extension);
            var absolutePath = Path.Combine(storageRoot, safeName);

            try
            {
                using (var stream = System.IO.File.Create(absolutePath))
                {
                    await file.CopyToAsync(stream);
                }

                var record = new UploadRecord
                {
                    OriginalFileName = Path.GetFileName(file.FileName),
                    StoredFileName = safeName,
                    ContentType = file.ContentType ?? "application/octet-stream",
                    FileSizeBytes = file.Length,
                    UploadedAtUtc = DateTimeOffset.UtcNow,
                    RelativeUrl = BuildRelativeUrl(absolutePath)
                };

                _context.Uploads.Add(record);
                SuccessfulUploads++;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "保存文件 {File}", file.FileName);
                UploadErrors.Add($"{file.FileName} 上传失败，请稍后重试。");
            }
        }

        if (_context.ChangeTracker.HasChanges())
        {
            await _context.SaveChangesAsync();
        }

        if (UploadErrors.Count == 0 && SuccessfulUploads > 0)
        {
            return RedirectToPage();
        }

        await LoadRecentUploadsAsync();
        return Page();
    }

    private async Task LoadRecentUploadsAsync()
    {
        RecentUploads = await _context.Uploads
            .OrderByDescending(u => u.UploadedAtUtc)
            .Take(12)
            .AsNoTracking()
            .ToListAsync();
    }

    private string GenerateFileName(string extension)
    {
        var prefix = string.IsNullOrWhiteSpace(_settings.NasPrefix) ? "Nas" : _settings.NasPrefix.Trim();
        var timestamp = DateTimeOffset.UtcNow.ToUniversalTime().ToString("yyyyMMdd_HHmmss");
        var shortToken = Guid.NewGuid().ToString("N")[..6];
        var safeExtension = string.IsNullOrWhiteSpace(extension) ? string.Empty : extension.ToLowerInvariant();
        return $"{prefix}_{timestamp}_{shortToken}{safeExtension}";
    }

    private string ResolveStorageRoot()
    {
        if (string.IsNullOrWhiteSpace(_settings.StorageRoot))
        {
            return Path.Combine(_environment.WebRootPath, "uploads");
        }

        var trimmed = _settings.StorageRoot.Trim();
        if (Path.IsPathRooted(trimmed))
        {
            return trimmed;
        }

        return Path.Combine(_environment.ContentRootPath, trimmed);
    }

    private string BuildRelativeUrl(string absolutePath)
    {
        if (absolutePath.StartsWith(_environment.WebRootPath, StringComparison.OrdinalIgnoreCase))
        {
            var relativePath = Path.GetRelativePath(_environment.WebRootPath, absolutePath)
                .Replace("\\", "/");
            return "/" + relativePath.TrimStart('/');
        }

        return string.Empty;
    }

    public bool LooksLikeImage(string fileName)
    {
        var extension = Path.GetExtension(fileName);
        return extension.Equals(".jpg", StringComparison.OrdinalIgnoreCase)
               || extension.Equals(".jpeg", StringComparison.OrdinalIgnoreCase)
               || extension.Equals(".png", StringComparison.OrdinalIgnoreCase)
               || extension.Equals(".webp", StringComparison.OrdinalIgnoreCase)
               || extension.Equals(".gif", StringComparison.OrdinalIgnoreCase)
               || extension.Equals(".bmp", StringComparison.OrdinalIgnoreCase);
    }

    public async Task<IActionResult> OnGetDownloadAsync(int id)
    {
        var record = await _context.Uploads.FindAsync(id);
        if (record is null)
        {
            return NotFound();
        }

        var storageRoot = ResolveStorageRoot();
        var absolutePath = Path.Combine(storageRoot, record.StoredFileName);
        if (!System.IO.File.Exists(absolutePath))
        {
            return NotFound();
        }

        var contentType = string.IsNullOrWhiteSpace(record.ContentType)
            ? "application/octet-stream"
            : record.ContentType;

        return PhysicalFile(absolutePath, contentType, record.OriginalFileName);
    }
}
