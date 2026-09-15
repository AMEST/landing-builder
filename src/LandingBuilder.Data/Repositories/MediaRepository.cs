using LandingBuilder.Core.Interfaces;
using LandingBuilder.Core.Models;
using MongoDB.Bson;
using MongoDB.Driver;
using MongoDB.Driver.GridFS;

namespace LandingBuilder.Data.Repositories;

public class MediaRepository : IMediaRepository
{
    private const string FilesCollection = "fs.files";
    private const string ChunksCollection = "fs.chunks";
    private const int GridFsChunkSize = 261120;

    private readonly IGridFSBucket _bucket;
    private readonly IMongoCollection<BsonDocument> _files;
    private readonly IMongoCollection<BsonDocument> _chunks;

    public MediaRepository(IMongoDatabase database)
    {
        _bucket = new GridFSBucket(database);
        _files = database.GetCollection<BsonDocument>(FilesCollection);
        _chunks = database.GetCollection<BsonDocument>(ChunksCollection);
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

    public async Task<byte[]?> ReadAllBytesAsync(string id)
    {
        if (!ObjectId.TryParse(id, out var objectId))
            return null;
        try
        {
            using var stream = await _bucket.OpenDownloadStreamAsync(objectId);
            using var buffer = new MemoryStream();
            await stream.CopyToAsync(buffer);
            return buffer.ToArray();
        }
        catch (GridFSFileNotFoundException)
        {
            return null;
        }
    }

    public async Task DeleteAllAsync()
    {
        await _files.DeleteManyAsync(FilterDefinition<BsonDocument>.Empty);
        await _chunks.DeleteManyAsync(FilterDefinition<BsonDocument>.Empty);
    }

    public async Task RestoreManyAsync(IReadOnlyCollection<MediaRestoreItem> items)
    {
        foreach (var item in items)
        {
            if (!ObjectId.TryParse(item.Id, out var fileId) || item.Content.Length == 0)
                continue;

            await _files.InsertOneAsync(new BsonDocument
            {
                ["_id"] = fileId,
                ["length"] = (long)item.Content.Length,
                ["chunkSize"] = GridFsChunkSize,
                ["uploadDate"] = item.UploadDate.ToUniversalTime(),
                ["filename"] = item.FileName,
                ["metadata"] = new BsonDocument
                {
                    ["originalName"] = item.OriginalName,
                    ["contentType"] = item.ContentType,
                    ["uploadedBy"] = item.UploadedBy ?? string.Empty
                }
            });

            for (var i = 0; i * GridFsChunkSize < item.Content.Length; i++)
            {
                var offset = i * GridFsChunkSize;
                var slice = item.Content.AsSpan(offset, Math.Min(GridFsChunkSize, item.Content.Length - offset)).ToArray();
                await _chunks.InsertOneAsync(new BsonDocument
                {
                    ["_id"] = ObjectId.GenerateNewId(),
                    ["files_id"] = fileId,
                    ["n"] = i,
                    ["data"] = new BsonBinaryData(slice)
                });
            }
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
            Size = doc.GetValue("length", 0L).ToInt64(),
            UploadDate = doc.GetValue("uploadDate", BsonDateTime.Create(DateTime.UtcNow)).AsBsonDateTime.ToUniversalTime(),
            UploadedBy = meta.Contains("uploadedBy") && meta["uploadedBy"].AsString.Length > 0
                ? meta["uploadedBy"].AsString
                : null
        };
    }
}