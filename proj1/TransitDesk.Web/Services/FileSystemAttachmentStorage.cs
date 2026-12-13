namespace TransitDesk.Web.Services;

public class FileSystemAttachmentStorage : IAttachmentStorage
{
    private const long MaxFileSize = 5 * 1024 * 1024;

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".pdf"
    };

    private readonly string _uploadDirectory;

    public FileSystemAttachmentStorage(IWebHostEnvironment environment)
    {
        _uploadDirectory = Path.Combine(environment.ContentRootPath, "App_Data", "Uploads");
    }

    public string? Validate(IFormFile file)
    {
        if (file.Length > MaxFileSize)
        {
            return "Rozmiar załącznika nie może przekraczać 5 MB.";
        }

        if (!AllowedExtensions.Contains(Path.GetExtension(file.FileName)))
        {
            return "Dozwolone są wyłącznie pliki .jpg, .jpeg, .png i .pdf.";
        }

        return null;
    }

    public async Task<string> SaveAsync(IFormFile file, CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var storedFileName = $"{Guid.NewGuid()}{extension}";

        Directory.CreateDirectory(_uploadDirectory);
        var targetPath = Path.Combine(_uploadDirectory, storedFileName);

        await using var fileStream = new FileStream(targetPath, FileMode.CreateNew);
        await file.CopyToAsync(fileStream, cancellationToken);
        
        return storedFileName;
    }
}