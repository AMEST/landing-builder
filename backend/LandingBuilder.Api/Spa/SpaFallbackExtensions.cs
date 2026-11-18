using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using LandingBuilder.Api.Mcp;
using LandingBuilder.Api.Services;
using LandingBuilder.Shared.DTOs;
using Microsoft.AspNetCore.Http;

namespace LandingBuilder.Api.Spa;

public static class SpaFallbackExtensions
{
    private const string MetaMarker = "<!--app-meta-->";
    private static readonly Regex TitleTag = new(@"<title[^>]*>.*?</title>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly ConcurrentDictionary<string, string> IndexHtmlCache = new();

    public static void MapSpaFallbackWithMeta(this WebApplication app)
    {
        app.MapWhen(
            ctx => !ctx.IsMcpRequest()
                && !ctx.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase)
                && !ctx.Request.Path.StartsWithSegments("/health", StringComparison.OrdinalIgnoreCase),
            staticApp =>
            {
                staticApp.Use(InterceptIndexRequestAsync);
                staticApp.UseStaticFiles();
                staticApp.Run(ServeSpaFallbackAsync);
            });
    }

    private static async Task InterceptIndexRequestAsync(HttpContext ctx, RequestDelegate next)
    {
        var path = ctx.Request.Path.Value ?? "/";
        if (HttpMethods.IsGet(ctx.Request.Method) && (path == "/" || path.EndsWith("/index.html", StringComparison.OrdinalIgnoreCase)))
        {
            await ServePatchedIndexAsync(ctx);
            return;
        }

        await next(ctx);
    }

    private static Task ServeSpaFallbackAsync(HttpContext ctx)
        => ServePatchedIndexAsync(ctx);

    private static async Task ServePatchedIndexAsync(HttpContext ctx)
    {
        var html = await GetIndexHtmlAsync(ctx);
        var meta = await ctx.RequestServices.GetRequiredService<ISpaMetaAppService>()
            .GetForPathAsync(ctx.Request.Host.Host ?? string.Empty, ctx.Request.Path.Value ?? "/");

        html = TitleTag.Replace(html, $"<title>{HtmlEncode(meta.Title)}</title>");
        html = html.Replace(MetaMarker, BuildMetaTags(meta, ctx), StringComparison.Ordinal);

        ctx.Response.ContentType = "text/html; charset=utf-8";
        await ctx.Response.WriteAsync(html, Encoding.UTF8);
    }

    private static Task<string> GetIndexHtmlAsync(HttpContext ctx)
    {
        var webRoot = ctx.RequestServices.GetRequiredService<IWebHostEnvironment>().WebRootPath;
        return Task.FromResult(IndexHtmlCache.GetOrAdd(webRoot, LoadIndexHtml));
    }

    private static string LoadIndexHtml(string webRoot)
    {
        var path = Path.Combine(webRoot, "index.html");
        if (!File.Exists(path))
            throw new FileNotFoundException("index.html не найден в wwwroot", path);
        return File.ReadAllText(path);
    }

    private static string BuildMetaTags(SpaMetaDto meta, HttpContext ctx)
    {
        var sb = new StringBuilder();
        sb.Append('\n');
        sb.Append("<meta name=\"robots\" content=\"index, follow\">\n");
        sb.Append("<meta name=\"description\" content=\"").Append(HtmlEncode(meta.Description ?? string.Empty)).Append("\">\n");
        sb.Append("<meta property=\"og:site_name\" content=\"").Append(HtmlEncode(SiteName(meta))).Append("\">\n");
        sb.Append("<meta property=\"og:title\" content=\"").Append(HtmlEncode(meta.Title)).Append("\">\n");
        if (!string.IsNullOrEmpty(meta.Description))
            sb.Append("<meta property=\"og:description\" content=\"").Append(HtmlEncode(meta.Description)).Append("\">\n");
        var ogImage = ResolveAbsoluteUrl(ctx.Request.Scheme, ctx.Request.Host.ToString(), meta.OgImage);
        if (!string.IsNullOrEmpty(ogImage))
        {
            sb.Append("<meta property=\"og:image\" content=\"").Append(HtmlEncode(ogImage)).Append("\">\n");
            sb.Append("<meta property=\"og:image:width\" content=\"1200\">\n");
            sb.Append("<meta property=\"og:image:height\" content=\"630\">\n");
            sb.Append("<meta name=\"twitter:card\" content=\"summary_large_image\">\n");
        }
        sb.Append("<meta property=\"og:type\" content=\"website\">\n");
        sb.Append("<meta property=\"og:url\" content=\"").Append(HtmlEncode(CanonicalUrl(ctx))).Append("\">\n");
        sb.Append("<link rel=\"canonical\" href=\"").Append(HtmlEncode(CanonicalUrl(ctx))).Append("\">");

        return sb.ToString();
    }

    private static string SiteName(SpaMetaDto meta)
    {
        var dash = meta.Title.LastIndexOf(" - ", StringComparison.Ordinal);
        return dash > 0 ? meta.Title[(dash + 3)..] : meta.Title;
    }

    private static string CanonicalUrl(HttpContext ctx)
        => $"{ctx.Request.Scheme}://{ctx.Request.Host}{ctx.Request.Path}{ctx.Request.QueryString}";

    public static string? ResolveAbsoluteUrl(string scheme, string host, string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return null;

        var value = url.Trim();
        if (value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || value.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            return value;
        if (value.StartsWith("//", StringComparison.Ordinal))
            return $"{scheme}:{value}";
        if (value.StartsWith("/", StringComparison.Ordinal))
            return $"{scheme}://{host}{value}";
        return $"{scheme}://{host}/{value}";
    }

    private static string HtmlEncode(string value)
        => WebUtility.HtmlEncode(value);
}