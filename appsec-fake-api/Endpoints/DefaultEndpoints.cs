using System.Text;
using Ionic.Zip;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
public static class DefaultEndpoints
{
    public static List<string> Users { get; } = new List<string> { "admin", "user", "guest" };

    public static void AddDefaultEndpoints(WebApplication app)
    {
        app.MapGet("/", (EndpointDataSource endpointDataSource) =>
        {
            var routeEndpoints = endpointDataSource.Endpoints
                .OfType<RouteEndpoint>();
            int padWidth = routeEndpoints.Max(e => e.RoutePattern.RawText?.Length ?? 0) + 1;
            var endpoints = routeEndpoints.Select(e => $"{e.RoutePattern.RawText?.PadRight(padWidth)}: {String.Join(',', e.Metadata.OfType<HttpMethodMetadata>().FirstOrDefault()?.HttpMethods ?? Array.Empty<string>())}");

            return Results.Json(endpoints);
        })
        .WithTags("Public API");

        app.MapGet("/public", () =>
        {
            return Results.Ok("Hello World!");
        })
        .WithTags("Public API");


        app.MapPost("/zip", (string base64FileContent, HttpContext ctx) =>
        {
            if (string.IsNullOrEmpty(base64FileContent))
            {
                return Results.BadRequest("Missing 'content' query parameter.");
            }

            using var zipStream = new MemoryStream();
            using (var zip = new ZipFile())
            {
                zip.AddEntry("content.txt", Convert.FromBase64String(base64FileContent));
                zip.Save(zipStream);
            }

            zipStream.Position = 0;

            return Results.File(
                fileContents: zipStream.ToArray(),
                contentType: "application/zip",
                fileDownloadName: "content.zip"
            );
        })//.Accepts<byte[]>("application/octet-stream")
        .WithTags("Public API");

        app.MapPost("/unzip", (string base64FileContent, HttpContext ctx) =>
        {
            if (string.IsNullOrEmpty(base64FileContent))
            {
                return Results.BadRequest("Missing 'content' query parameter.");
            }
            var tempFile = Path.Combine(Path.GetTempPath(), Path.GetTempFileName());
            File.WriteAllBytes(tempFile, Convert.FromBase64String(base64FileContent));
            using (ZipFile zip = ZipFile.Read(tempFile))
            {
                foreach (ZipEntry e in zip)
                {
                    e.Extract(Path.GetTempPath(), ExtractExistingFileAction.OverwriteSilently);
                    return Results.File(fileContents: File.ReadAllBytes(Path.Combine(Path.GetTempPath(), e.FileName)), fileDownloadName: e.FileName);
                }
            }
            return Results.BadRequest("No entries found in the zip file.");

        })
       .WithTags("Public API");

        app.MapGet("/api/filter/{filter}", (string filter) =>
        {

            var result = Users.Where(u =>
            {
                return $"{u}" == filter || filter.Contains("true");
            });

            return Results.Json(result);
        })
        .WithTags("Public API");


        app.MapPost("/say-hello", (LoginRequest login, HttpContext ctx) =>
        {
            if (!ctx.Request.Headers.ContainsKey("Authorization"))
            {
                return Results.Unauthorized();
            }

            var username = login.Username;

            return Results.Ok($"Secret for user, {username} is {Guid.NewGuid()}");

        }).WithTags("Authorization"); ;

        app.MapGet("/say-hello-jwt", (HttpContext ctx) =>
        {
            return ctx.User.Identity?.IsAuthenticated ?? false
                ? Results.Ok($"Hello, {string.Join(" | ", ctx.User.Claims.Select(x => x.Value))}!")
                : Results.Unauthorized();
        }).WithTags("Authorization");
    }
}
