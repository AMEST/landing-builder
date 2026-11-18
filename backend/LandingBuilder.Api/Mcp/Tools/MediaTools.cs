using System.ComponentModel;
using LandingBuilder.Api.Services;
using LandingBuilder.Core.Services;
using LandingBuilder.Core.Settings;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace LandingBuilder.Api.Mcp.Tools;

[McpServerToolType]
public sealed class MediaTools(McpToolExecutor tools, IMediaAppService media, IOptions<MediaOptions> options)
{
    [McpServerTool(Name = "list_media", ReadOnly = true, OpenWorld = false)]
    [Description("List media metadata. Filter filenames by a search fragment or by MIME type.")]
    public Task<CallToolResult> ListMedia(string? search = null, string? mime = null, int page = 1, int pageSize = 20) =>
        tools.RunAsync(async user => ToolPage.From((await media.ListAsync(user)).Where(file =>
            (search is null || file.OriginalName.Contains(search, StringComparison.OrdinalIgnoreCase))
            && (mime is null || string.Equals(file.ContentType, mime, StringComparison.OrdinalIgnoreCase))), page, pageSize));

    [McpServerTool(Name = "get_media", ReadOnly = true, OpenWorld = false)]
    [Description("Get media metadata and a URL. Set includeContent to fetch the file as standard base64 within the server's media size limit.")]
    public Task<CallToolResult> GetMedia(string mediaId, bool includeContent = false, CancellationToken cancellationToken = default) =>
        tools.RunAsync(async user =>
        {
            var info = await media.GetMetaAsync(user, McpToolExecutor.RequireId(mediaId));
            if (info is null || !includeContent) return info;
            if (info.Size > McpTransportLimits.MediaBytes(options.Value))
                throw new DomainValidationException("file_too_large", "Use the media URL to download this file.");
            var content = await media.GetAsync(mediaId);
            if (content is null) return null;
            await using var stream = content.Stream;
            var bytes = new byte[checked((int)info.Size)];
            await stream.ReadExactlyAsync(bytes, cancellationToken);
            return (object)new { media = info, contentBase64 = Convert.ToBase64String(bytes) };
        }, mediaId);

    [McpServerTool(Name = "upload_media", Destructive = false, OpenWorld = true)]
    [Description("Upload a small file by providing a filename, allowed MIME type and standard base64 data. Returns a media ID and public URL for block props.")]
    public Task<CallToolResult> UploadMedia(string fileName, string mime, string base64) =>
        tools.RunAsync(async user =>
        {
            if (string.IsNullOrWhiteSpace(fileName) || fileName.Length > 255 || fileName is "." or ".."
                || fileName.Any(c => char.IsControl(c) || c is '/' or '\\'))
                throw new DomainValidationException("invalid_file_name", "Provide a filename without directories.");
            var maximum = McpTransportLimits.MediaBytes(options.Value);
            if (base64.Length > McpTransportLimits.EncodedLength(maximum))
                throw new DomainValidationException("file_too_large", "The file exceeds the media size limit.");
            if (base64.Length == 0)
                throw new DomainValidationException("empty_file", "The file is empty.");
            if (base64.Any(char.IsWhiteSpace))
                throw new DomainValidationException("invalid_base64", "Use standard padded base64 without whitespace.");
            byte[] bytes;
            try { bytes = Convert.FromBase64String(base64); }
            catch (FormatException) { throw new DomainValidationException("invalid_base64", "Use standard padded base64."); }
            if (bytes.Length > maximum)
                throw new DomainValidationException("file_too_large", "The file exceeds the media size limit.");

            await using var stream = new MemoryStream(bytes, writable: false);
            var file = await media.UploadAsync(user, stream, fileName, fileName, mime, bytes.LongLength);
            return new { mediaId = file.Id, file.Url, file.OriginalName, file.ContentType, file.Size, file.UploadDate };
        });

    [McpServerTool(Name = "delete_media", Destructive = true, OpenWorld = true)]
    [Description("Permanently delete a file and its public URL. Existing page references may stop working.")]
    public Task<CallToolResult> DeleteMedia(string mediaId) => tools.RunAsync(async user =>
        McpToolExecutor.Deleted(await media.DeleteAsync(user, McpToolExecutor.RequireId(mediaId)), mediaId), mediaId);
}
