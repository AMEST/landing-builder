using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using MongoDB.Bson;
using MongoDB.Driver;
using MongoDB.Driver.GridFS;

namespace LandingBuilder.Data.Repositories;

public class MediaRepository : IMediaRepository
{
    private const string FilesCollection = "fs.files";

    private readonly IGridFSBucket _bucket;
    private readonly IMongoCollection<BsonDocument> _files;

    public MediaRepository(IMongoDatabase database)
    {
        _bucket = new GridFSBucket(database);
        _files = database.GetCollection<BsonDocument>(FilesCollection);
    }

    public async Task<MediaFile?> GetMetaByIdAsync(string id)
    {
        if (!ObjectId.TryParse(id, out var objectId))
            return null;

        var doc = await _files.Find(f => f["_id"] == objectId).FirstOrDefaultAsync();
        return doc is null ? null : ToModel(doc);
    }

    public async Task<Stream?> OpenReadByIdAsync(string id)
    {
        if (!ObjectId.TryParse(id, out var objectId))
            return null;
        try
        {
            return await _bucket.OpenDownloadStreamAsync(objectId);
        }
        catch (GridFSFileNotFoundException)
        {
            return null;
        }
    }

    public async Task<MediaFile> SaveAsync(
        Stream stream, string fileName, string originalName, string contentType, string? uploadedBy)
    {
        var options = new GridFSUploadOptions
        {
            Metadata = new BsonDocument
            {
                ["originalName"] = originalName,
                ["contentType"] = contentType,
                ["uploadedBy"] = uploadedBy ?? string.Empty
            }
        };

        using var upload = await _bucket.OpenUploadStreamAsync(fileName, options);
        await stream.CopyToAsync(upload);
        await upload.CloseAsync();

        return new MediaFile
        {
            Id = upload.Id.ToString(),
            FileName = fileName,
            OriginalName = originalName,
            ContentType = contentType,
            Size = upload.Length,
            UploadDate = DateTime.UtcNow,
            UploadedBy = uploadedBy
        };
    }

    public async Task<IReadOnlyList<MediaFile>> GetAllAsync()
    {
        var docs = await _files
            .Find(FilterDefinition<BsonDocument>.Empty)
            .Sort(Builders<BsonDocument>.Sort.Descending("uploadDate"))
            .ToListAsync();
        return docs.Select(ToModel).ToList();
    }

    public async Task<bool> DeleteAsync(string id)
    {
        if (!ObjectId.TryParse(id, out var objectId))
            return false;
        try
        {
            await _bucket.DeleteAsync(objectId);
            return true;
        }
        catch (GridFSFileNotFoundException)
        {
            return false;
        }
    }

    private static MediaFile ToModel(BsonDocument doc)
    {
        var meta = doc.GetValue("metadata", new BsonDocument()).AsBsonDocument;
        return new MediaFile
        {
            Id = doc["_id"].AsObjectId.ToString(),
            FileName = doc.GetValue("filename", string.Empty).AsString,
            OriginalName = meta.GetValue("originalName", string.Empty).AsString,
            ContentType = meta.GetValue("contentType", "application/octet-stream").AsString,
            Size = doc.GetValue("length", 0L).AsInt64,
            UploadDate = doc.GetValue("uploadDate", BsonDateTime.Create(DateTime.UtcNow)).AsBsonDateTime.ToUniversalTime(),
            UploadedBy = meta.Contains("uploadedBy") && meta["uploadedBy"].AsString.Length > 0
                ? meta["uploadedBy"].AsString
                : null
        };
    }
}