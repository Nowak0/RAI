namespace TransitDesk.Web.Services;

public interface IAttachmentStorage
{
    string? Validate(IFormFile file);
    Task<string> SaveAsync(IFormFile file, CancellationToken cancellationToken);
}