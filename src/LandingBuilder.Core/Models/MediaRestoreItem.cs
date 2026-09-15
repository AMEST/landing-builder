namespace LandingBuilder.Core.Models;

public class MediaRestoreItem
{
    public string Id { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string OriginalName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public string? UploadedBy { get; set; }
    public DateTime UploadDate { get; set; }
    public byte[] Content { get; set; } = Array.Empty<byte>();
}