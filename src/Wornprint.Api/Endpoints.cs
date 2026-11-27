using System.Security.Claims;
using System.Text.Json;
using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using Wornprint.Core.Domain;
using Wornprint.Core.Matching;
using Wornprint.Core.Vision;
using Wornprint.Data;
using Wornprint.Data.Services;

namespace Wornprint.Api;

public record ShirtInput(string Title, string? Club, string? Season, string? KitType, string? Manufacturer,
    string? PlayerName, string? SquadNumber, string? NameOnBack, string? Notes, string[]? MatchOn = null);

public record FeatureInput(FeatureCategory Category, Permanence Permanence, string Region, string Description,
    int Distinctiveness, string? BestViews, bool UserVerified, bool Disabled);

public record LibraryInput(string Name, LibraryKind Kind, string Location);
public record UploadStartInput(string? Name);
public record RunInput(int ShirtId, int LibraryId, bool Economy = false);
public record ReviewInput(ReviewStatus Review, string? Note);

public static class Endpoints
{
    // ------------------------------------------------------------------ shirts
    public static void MapShirtEndpoints(this WebApplication app)
    {
        var g = app.MapGroup("/api/shirts").RequireAuthorization();

        g.MapGet("", async (WornprintDbContext db, ClaimsPrincipal user) =>
        {
            var cid = await db.CurrentCompanyIdAsync(user.Uid());
            return await db.Shirts.Where(s => s.CompanyId == cid).OrderByDescending(s => s.Id).Select(s => new
            {
                s.Id, s.Title, s.Club, s.Season, s.KitType, s.PlayerName, s.SquadNumber, s.FingerprintStatus,
                ImageCount = s.Images.Count, FeatureCount = s.Features.Count,
                // The photo the user picked as default, otherwise the first one (by view).
                CoverImageId = s.Images.OrderByDescending(i => i.IsDefault).ThenBy(i => i.View).ThenBy(i => i.Id).Select(i => (int?)i.Id).FirstOrDefault(),
            }).ToListAsync();
        });

        g.MapPost("", async (ShirtInput input, WornprintDbContext db, ClaimsPrincipal user) =>
        {
            if (await db.CurrentCompanyIdAsync(user.Uid()) is not int cid) return NoCompany();
            var shirt = Apply(new Shirt(), input);
            shirt.OwnerId = user.Uid();
            shirt.CompanyId = cid;
            db.Shirts.Add(shirt);
            await db.SaveChangesAsync();
            return Results.Ok(new { shirt.Id });
        });

        g.MapGet("/{id:int}", async (int id, WornprintDbContext db, ClaimsPrincipal user) =>
        {
            var uid = user.Uid();
            var s = await db.Shirts.Include(x => x.Images).Include(x => x.Features).AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && db.MyCompanyIds(uid).Contains(x.CompanyId));
            if (s is null) return Results.NotFound();
            return Results.Ok(new
            {
                s.Id, s.Title, s.Club, s.Season, s.KitType, s.Manufacturer, s.PlayerName, s.SquadNumber, s.NameOnBack, s.Notes,
                MatchOn = string.IsNullOrEmpty(s.MatchOn) ? Array.Empty<string>() : s.MatchOn.Split(','),
                s.FingerprintStatus, s.FingerprintUtc, s.FingerprintSummary, s.FingerprintError, s.ObservedKit,
                Images = s.Images.OrderBy(i => i.View).Select(i => new { i.Id, i.View, i.IsDefault, i.Notes, i.OriginalFileName }),
                Features = s.Features.Where(f => !f.Archived).OrderBy(f => f.Permanence).ThenByDescending(f => f.Distinctiveness).ThenBy(f => f.Id),
            });
        });

        g.MapPut("/{id:int}", async (int id, ShirtInput input, WornprintDbContext db, ClaimsPrincipal user) =>
        {
            var uid = user.Uid();
            var s = await db.Shirts.FirstOrDefaultAsync(x => x.Id == id && db.MyCompanyIds(uid).Contains(x.CompanyId));
            if (s is null) return Results.NotFound();
            Apply(s, input);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        g.MapDelete("/{id:int}", async (int id, WornprintDbContext db, StoragePaths paths, ClaimsPrincipal user) =>
        {
            var uid = user.Uid();
            var s = await db.Shirts.FirstOrDefaultAsync(x => x.Id == id && db.MyCompanyIds(uid).Contains(x.CompanyId));
            if (s is null) return Results.NotFound();
            await DeleteRunsAsync(db, db.Runs.Where(r => r.ShirtId == id));
            db.Shirts.Remove(s);
            await db.SaveChangesAsync();
            var folder = Path.Combine(paths.Root, "shirts", id.ToString());
            if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
            return Results.NoContent();
        });

        g.MapPost("/{id:int}/images", async (int id, HttpRequest request, WornprintDbContext db, StoragePaths paths, ClaimsPrincipal user) =>
        {
            var uid = user.Uid();
            if (!await db.Shirts.AnyAsync(s => s.Id == id && db.MyCompanyIds(uid).Contains(s.CompanyId))) return Results.NotFound();
            var form = await request.ReadFormAsync();
            if (!Enum.TryParse<ShirtView>(form["view"], out var view)) return Results.BadRequest("view is required (Front, Back, Left, Right, Sleeve, Collar).");
            var folder = paths.ShirtFolder(id);
            var added = new List<int>();
            foreach (var file in form.Files)
            {
                var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!ImageLoader.IsSupported(file.FileName)) return Results.BadRequest($"{file.FileName}: unsupported file type.");
                var path = Path.Combine(folder, $"{Guid.NewGuid():N}{ext}");
                await using (var fs = File.Create(path)) await file.CopyToAsync(fs);
                var img = new ShirtImage { ShirtId = id, FilePath = path, OriginalFileName = file.FileName, View = view, Notes = form["notes"] };
                db.ShirtImages.Add(img);
                await db.SaveChangesAsync();
                added.Add(img.Id);
            }
            return Results.Ok(added);
        }).DisableAntiforgery();

        g.MapPost("/{id:int}/fingerprint", async (int id, FingerprintService svc, WornprintDbContext db, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var uid = user.Uid();
            if (!await db.Shirts.AnyAsync(s => s.Id == id && db.MyCompanyIds(uid).Contains(s.CompanyId))) return Results.NotFound();
            try
            {
                await svc.BuildAsync(id, ct);
                return Results.NoContent();
            }
            catch (Exception ex) when (ex is InvalidOperationException or VisionRefusedException or Anthropic.Exceptions.AnthropicException)
            {
                return Results.Problem(ex.Message, statusCode: 400);
            }
        });

        g.MapPost("/{id:int}/features", async (int id, FeatureInput input, WornprintDbContext db, ClaimsPrincipal user) =>
        {
            var uid = user.Uid();
            if (!await db.Shirts.AnyAsync(s => s.Id == id && db.MyCompanyIds(uid).Contains(s.CompanyId))) return Results.NotFound();
            var f = Apply(new ShirtFeature { ShirtId = id, CreatedByUser = true }, input);
            db.ShirtFeatures.Add(f);
            await db.SaveChangesAsync();
            return Results.Ok(f);
        });

        app.MapPut("/api/features/{id:int}", async (int id, FeatureInput input, WornprintDbContext db, ClaimsPrincipal user) =>
        {
            var uid = user.Uid();
            var f = await db.ShirtFeatures.Include(x => x.Shirt).FirstOrDefaultAsync(x => x.Id == id);
            if (f is null || !await db.IsMemberAsync(uid, f.Shirt!.CompanyId)) return Results.NotFound();
            Apply(f, input);
            await db.SaveChangesAsync();
            return Results.Ok(f);
        }).RequireAuthorization();

        app.MapDelete("/api/features/{id:int}", async (int id, WornprintDbContext db, ClaimsPrincipal user) =>
        {
            var uid = user.Uid();
            var f = await db.ShirtFeatures.Include(x => x.Shirt).FirstOrDefaultAsync(x => x.Id == id);
            if (f is null || !await db.IsMemberAsync(uid, f.Shirt!.CompanyId)) return Results.NotFound();
            // Findings that referenced it keep their text but lose the link.
            await db.FeatureFindings.Where(x => x.ShirtFeatureId == id).ExecuteUpdateAsync(s => s.SetProperty(x => x.ShirtFeatureId, (int?)null));
            db.ShirtFeatures.Remove(f);
            await db.SaveChangesAsync();
            return Results.NoContent();
        }).RequireAuthorization();

        app.MapGet("/api/shirt-images/{id:int}/file", async (int id, WornprintDbContext db, ClaimsPrincipal user, HttpContext http) =>
        {
            var uid = user.Uid();
            var img = await db.ShirtImages.Include(i => i.Shirt).FirstOrDefaultAsync(i => i.Id == id);
            if (img is null || !await db.IsMemberAsync(uid, img.Shirt!.CompanyId) || !File.Exists(img.FilePath)) return Results.NotFound();
            // A photo can be cropped in place (same address, new file), so browsers must check it's still current.
            // The tag is the file's name, which changes with every edit; unchanged photos come back as 304.
            http.Response.Headers.CacheControl = "private, no-cache";
            return Results.File(img.FilePath, ImageLoader.MediaTypeFor(img.FilePath),
                entityTag: new Microsoft.Net.Http.Headers.EntityTagHeaderValue($"\"{Path.GetFileNameWithoutExtension(img.FilePath)}\""));
        }).RequireAuthorization();

        app.MapDelete("/api/shirt-images/{id:int}", async (int id, WornprintDbContext db, ClaimsPrincipal user) =>
        {
            var uid = user.Uid();
            var img = await db.ShirtImages.Include(i => i.Shirt).FirstOrDefaultAsync(i => i.Id == id);
            if (img is null || !await db.IsMemberAsync(uid, img.Shirt!.CompanyId)) return Results.NotFound();
            db.ShirtImages.Remove(img);
            // Features located on this photo lose their highlight box.
            await db.ShirtFeatures.Where(f => f.RefImageId == id)
                .ExecuteUpdateAsync(s => s.SetProperty(f => f.RefImageId, (int?)null).SetProperty(f => f.RefBox, (string?)null));
            await db.SaveChangesAsync();
            if (File.Exists(img.FilePath)) File.Delete(img.FilePath);
            return Results.NoContent();
        }).RequireAuthorization();

        // Makes this photo the shirt's thumbnail (the shirts list and grid show it). Only one per shirt.
        app.MapPost("/api/shirt-images/{id:int}/default", async (int id, WornprintDbContext db, ClaimsPrincipal user) =>
        {
            var uid = user.Uid();
            var img = await db.ShirtImages.Include(i => i.Shirt).FirstOrDefaultAsync(i => i.Id == id);
            if (img is null || !await db.IsMemberAsync(uid, img.Shirt!.CompanyId)) return Results.NotFound();
            await db.ShirtImages.Where(i => i.ShirtId == img.ShirtId && i.Id != id && i.IsDefault)
                .ExecuteUpdateAsync(s => s.SetProperty(i => i.IsDefault, false));
            img.IsDefault = true;
            await db.SaveChangesAsync();
            return Results.NoContent();
        }).RequireAuthorization();

        // Crops (and/or rotates) a reference photo that's already uploaded. Everything that points at a place on the
        // photo is moved with it, using the same numbers as the photo itself: each detail's box, and the shirt's
        // logo/crest/sponsor landmarks when they were found on this photo. Details cut out of the photo lose their
        // box (they still exist, just without a highlight). The untouched original is kept in an "originals" folder.
        app.MapPost("/api/shirt-images/{id:int}/edit", async (int id, PhotoEditInput input, WornprintDbContext db, ClaimsPrincipal user) =>
        {
            var uid = user.Uid();
            var img = await db.ShirtImages.Include(i => i.Shirt).FirstOrDefaultAsync(i => i.Id == id);
            if (img is null || !await db.IsMemberAsync(uid, img.Shirt!.CompanyId)) return Results.NotFound();
            if (!File.Exists(img.FilePath)) return Results.NotFound("The photo file is missing.");
            var edit = new PhotoEdit.Edit(input.QuarterTurns, input.X, input.Y, input.W, input.H);
            if (!edit.IsValid) return Results.BadRequest("That crop doesn't fit the photo. Please try again.");
            if (edit.IsNoOp) return Results.Ok(new { Moved = 0, CutOff = 0, LandmarksKept = (int?)null });

            var bytes = await File.ReadAllBytesAsync(img.FilePath);
            byte[] edited;
            try { edited = PhotoEdit.Apply(bytes, edit); }
            catch (Exception) { return Results.BadRequest("That photo couldn't be edited."); }

            // Save the new photo under a new name (so browsers don't show a cached copy) and keep the original.
            var folder = Path.GetDirectoryName(img.FilePath)!;
            var newPath = Path.Combine(folder, $"{Guid.NewGuid():N}.jpg");
            await File.WriteAllBytesAsync(newPath, edited);
            var originals = Directory.CreateDirectory(Path.Combine(folder, "originals")).FullName;
            var oldPath = img.FilePath;

            // Move the boxes.
            int moved = 0, cutOff = 0;
            foreach (var f in await db.ShirtFeatures.Where(f => f.RefImageId == id).ToListAsync())
            {
                var box = PhotoEdit.MoveBox(f.RefBox, edit);
                if (box is null) { f.RefBox = null; f.RefImageId = null; cutOff++; }
                else { f.RefBox = box; moved++; }
            }
            int? landmarksKept = null;
            if (LandmarkSet.Parse(img.Shirt.LandmarksJson) is { ImageId: { } lmImage } lm && lmImage == id)
            {
                var next = lm with { Logo = PhotoEdit.MoveBox(lm.Logo, edit), Crest = PhotoEdit.MoveBox(lm.Crest, edit), Sponsor = PhotoEdit.MoveBox(lm.Sponsor, edit) };
                landmarksKept = new[] { next.Logo, next.Crest, next.Sponsor }.Count(b => b is not null);
                img.Shirt.LandmarksJson = landmarksKept > 0 ? next.ToJson() : null;
            }
            img.FilePath = newPath;
            await db.SaveChangesAsync();

            try { File.Move(oldPath, Path.Combine(originals, Path.GetFileName(oldPath)), overwrite: true); }
            catch (IOException) { /* the edit stands; the original just stays where it was */ }
            return Results.Ok(new { Moved = moved, CutOff = cutOff, LandmarksKept = landmarksKept });
        }).RequireAuthorization();
    }

    public record PhotoEditInput(int QuarterTurns, double X, double Y, double W, double H);

    // ------------------------------------------------------------------ libraries
    public static void MapLibraryEndpoints(this WebApplication app)
    {
        var g = app.MapGroup("/api/libraries").RequireAuthorization();

        g.MapGet("", async (WornprintDbContext db, ClaimsPrincipal user) =>
        {
            var cid = await db.CurrentCompanyIdAsync(user.Uid());
            return await db.Libraries.Where(l => l.CompanyId == cid).OrderBy(l => l.Name).Select(l => new
            {
                l.Id, l.Name, l.Kind, l.Location, l.LastIndexedUtc,
                ImageCount = l.Images.Count(i => !i.Missing),
                EventCount = l.Images.Where(i => !i.Missing).Select(i => i.EventName).Distinct().Count(),
            }).ToListAsync();
        });

        g.MapPost("", async (LibraryInput input, WornprintDbContext db, LibraryIndexer indexer, ClaimsPrincipal user, CancellationToken ct) =>
        {
            if (input.Kind == LibraryKind.Folder && !Directory.Exists(Environment.ExpandEnvironmentVariables(input.Location)))
                return Results.BadRequest($"Folder not found: {input.Location}");
            if (await db.CurrentCompanyIdAsync(user.Uid()) is not int cid) return NoCompany();
            var lib = new ImageLibrary { Name = input.Name.Trim(), Kind = input.Kind, Location = input.Location.Trim(), OwnerId = user.Uid(), CompanyId = cid };
            db.Libraries.Add(lib);
            await db.SaveChangesAsync(ct);
            var summary = input.Kind == LibraryKind.Folder ? await indexer.IndexAsync(lib.Id, ct) : null;
            return Results.Ok(new { lib.Id, summary });
        });

        // Create a library from match photos the user uploads (stored in a managed folder, then indexed like any folder).
        g.MapPost("/upload", async (HttpRequest request, WornprintDbContext db, LibraryIndexer indexer, StoragePaths paths, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var form = await request.ReadFormAsync(ct);
            if (form.Files.Count == 0) return Results.BadRequest("Add at least one photo.");
            if (form.Files.Any(f => !ImageLoader.IsSupported(f.FileName)))
                return Results.BadRequest("Only image files (JPEG, PNG, WebP) are supported.");

            if (await db.CurrentCompanyIdAsync(user.Uid()) is not int cid) return NoCompany();
            var name = string.IsNullOrWhiteSpace(form["name"]) ? $"Uploaded photos — {DateTime.Now:d MMM yyyy, HH:mm}" : form["name"].ToString().Trim();
            var lib = new ImageLibrary { Name = name, Kind = LibraryKind.Folder, Location = "", OwnerId = user.Uid(), CompanyId = cid };
            db.Libraries.Add(lib);
            await db.SaveChangesAsync(ct);

            var folder = paths.LibraryFolder(lib.Id);
            lib.Location = folder;
            foreach (var file in form.Files)
            {
                var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                var path = Path.Combine(folder, $"{Guid.NewGuid():N}{ext}");
                await using var fs = File.Create(path);
                await file.CopyToAsync(fs, ct);
            }
            await db.SaveChangesAsync(ct);
            var summary = await indexer.IndexAsync(lib.Id, ct);
            return Results.Ok(new { lib.Id, lib.Name, summary });
        }).DisableAntiforgery();

        // Folder uploads, in three steps so big folders go up in batches:
        //   1. POST /upload/start { name }            -> creates an empty managed library
        //   2. POST /{id}/files  (files + "paths")    -> saves each photo at its relative path, e.g. "Season 24-25/2024-05-19 Arsenal v Everton/IMG_01.jpg"
        //   3. POST /{id}/index                       -> indexes; the photo's folder name becomes its event
        g.MapPost("/upload/start", async (UploadStartInput input, WornprintDbContext db, StoragePaths paths, ClaimsPrincipal user, CancellationToken ct) =>
        {
            if (await db.CurrentCompanyIdAsync(user.Uid()) is not int cid) return NoCompany();
            var name = string.IsNullOrWhiteSpace(input.Name) ? $"Uploaded photos — {DateTime.Now:d MMM yyyy, HH:mm}" : input.Name.Trim();
            var lib = new ImageLibrary { Name = name, Kind = LibraryKind.Folder, Location = "", OwnerId = user.Uid(), CompanyId = cid };
            db.Libraries.Add(lib);
            await db.SaveChangesAsync(ct);
            lib.Location = paths.LibraryFolder(lib.Id);
            await db.SaveChangesAsync(ct);
            return Results.Ok(new { lib.Id, lib.Name });
        });

        g.MapPost("/{id:int}/files", async (int id, HttpRequest request, WornprintDbContext db, StoragePaths paths, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var uid = user.Uid();
            var lib = await db.Libraries.FirstOrDefaultAsync(l => l.Id == id && db.MyCompanyIds(uid).Contains(l.CompanyId), ct);
            if (lib is null) return Results.NotFound();
            if (!paths.IsManagedLibrary(lib.Location)) return Results.BadRequest("Photos can only be added to an uploaded photo set.");
            var form = await request.ReadFormAsync(ct);
            var relPaths = form["paths"];
            var root = Path.GetFullPath(lib.Location);
            var saved = 0;
            for (var i = 0; i < form.Files.Count; i++)
            {
                var file = form.Files[i];
                if (!ImageLoader.IsSupported(file.FileName)) continue;
                var rel = SafeRelativePath(i < relPaths.Count ? relPaths[i] : null, file.FileName);
                var target = Path.GetFullPath(Path.Combine(root, rel));
                if (!target.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) continue;
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                target = UniquePath(target);
                await using var fs = File.Create(target);
                await file.CopyToAsync(fs, ct);
                saved++;
            }
            return Results.Ok(new { saved });
        }).DisableAntiforgery();

        g.MapDelete("/{id:int}", async (int id, WornprintDbContext db, StoragePaths paths, ClaimsPrincipal user) =>
        {
            var uid = user.Uid();
            var lib = await db.Libraries.FirstOrDefaultAsync(l => l.Id == id && db.MyCompanyIds(uid).Contains(l.CompanyId));
            if (lib is null) return Results.NotFound();
            await DeleteRunsAsync(db, db.Runs.Where(r => r.LibraryId == id));
            db.Libraries.Remove(lib);
            await db.SaveChangesAsync();
            // Only delete files we own (uploaded sets); a user's own folder is never touched.
            if (paths.IsManagedLibrary(lib.Location) && Directory.Exists(lib.Location))
                try { Directory.Delete(lib.Location, recursive: true); } catch { /* best effort */ }
            return Results.NoContent();
        });

        g.MapPost("/{id:int}/index", async (int id, WornprintDbContext db, LibraryIndexer indexer, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var uid = user.Uid();
            if (!await db.Libraries.AnyAsync(l => l.Id == id && db.MyCompanyIds(uid).Contains(l.CompanyId))) return Results.NotFound();
            try { return Results.Ok(await indexer.IndexAsync(id, ct)); }
            catch (Exception ex) when (ex is DirectoryNotFoundException or NotSupportedException) { return Results.Problem(ex.Message, statusCode: 400); }
        });

        g.MapGet("/{id:int}/images", async (int id, WornprintDbContext db, ClaimsPrincipal user) =>
        {
            var uid = user.Uid();
            if (!await db.Libraries.AnyAsync(l => l.Id == id && db.MyCompanyIds(uid).Contains(l.CompanyId))) return Results.NotFound();
            return Results.Ok(await db.SourceImages.Where(i => i.LibraryId == id && !i.Missing).OrderBy(i => i.ExternalKey).Take(500)
                .Select(i => new { i.Id, i.ExternalKey, i.EventName, i.EventDate, i.Caption }).ToListAsync());
        });

        app.MapGet("/api/source-images/{id:int}/file", async (int id, WornprintDbContext db, ClaimsPrincipal user) =>
        {
            var uid = user.Uid();
            var img = await db.SourceImages.Include(i => i.Library).FirstOrDefaultAsync(i => i.Id == id);
            return img is null || !await db.IsMemberAsync(uid, img.Library!.CompanyId) || !File.Exists(img.FilePath)
                ? Results.NotFound() : Results.File(img.FilePath, ImageLoader.MediaTypeFor(img.FilePath));
        }).RequireAuthorization();

        // Close-ups for the report: a region of a match photo ("source") or a reference photo ("shirt"), in natural
        // colour or as a negative (pattern-enhanced and inverted, so the fabric pattern shows as dark lines).
        app.MapGet("/api/crop", async (string kind, int id, string box, string? mode, WornprintDbContext db, ImageLoader images, ClaimsPrincipal user) =>
        {
            var mine = db.MyCompanyIds(user.Uid());
            var path = kind switch
            {
                "source" => await db.SourceImages.Where(i => i.Id == id && mine.Contains(i.Library!.CompanyId)).Select(i => i.FilePath).FirstOrDefaultAsync(),
                "shirt" => await db.ShirtImages.Where(i => i.Id == id && mine.Contains(i.Shirt!.CompanyId)).Select(i => i.FilePath).FirstOrDefaultAsync(),
                _ => null,
            };
            if (path is null || !File.Exists(path)) return Results.NotFound();
            if (Boxes.Parse(box) is not { } b || !Boxes.InRange(b)) return Results.BadRequest("box must be x,y,w,h in thousandths.");
            var img = mode switch
            {
                "negative" => images.Crop(path, b, enhance: true, minLongEdge: 900, negative: true),
                "enhanced" => images.Crop(path, b, enhance: true, minLongEdge: 900),
                _ => images.Crop(path, b, enhance: false, minLongEdge: 900),
            };
            return Results.File(Convert.FromBase64String(img.Base64), img.MediaType);
        }).RequireAuthorization();
    }

    // ------------------------------------------------------------------ runs & report
    public static void MapRunEndpoints(this WebApplication app)
    {
        var g = app.MapGroup("/api/runs").RequireAuthorization();

        g.MapGet("", async (WornprintDbContext db, ClaimsPrincipal user) =>
        {
            var cid = await db.CurrentCompanyIdAsync(user.Uid());
            return await db.Runs.Where(r => r.CompanyId == cid).OrderByDescending(r => r.Id).Take(100).Select(r => new
            {
                r.Id, r.ShirtId, ShirtTitle = r.Shirt!.Title, r.LibraryId, LibraryName = r.Library!.Name,
                // The shirt's thumbnail: the photo picked as default, otherwise the first one (as on the shirts list).
                ShirtCoverImageId = r.Shirt.Images.OrderByDescending(i => i.IsDefault).ThenBy(i => i.View).ThenBy(i => i.Id).Select(i => (int?)i.Id).FirstOrDefault(),
                ShirtDetails = string.Join(" · ", new[] { r.Shirt.Club, r.Shirt.Season, r.Shirt.KitType }.Where(x => x != null && x != "")),
                r.Status, r.StatusMessage, r.CreatedUtc, r.FinishedUtc, r.TotalImages, r.CandidateCount, r.Economy, r.CostUsd,
                Matches = r.Sightings.Count(s => s.Comparison != null && (s.Comparison.Verdict == MatchVerdict.Match || s.Comparison.Verdict == MatchVerdict.ProbableMatch)),
            }).ToListAsync();
        });

        g.MapPost("", async (RunInput input, WornprintDbContext db, Channel<int> queue, ClaimsPrincipal user) =>
        {
            var uid = user.Uid();
            // The shirt and the library must both belong to one of the user's companies, and to the same one.
            var shirtCompany = await db.Shirts.Where(s => s.Id == input.ShirtId && db.MyCompanyIds(uid).Contains(s.CompanyId))
                .Select(s => (int?)s.CompanyId).FirstOrDefaultAsync();
            if (shirtCompany is not int cid) return Results.BadRequest("Unknown shirt.");
            if (!await db.Libraries.AnyAsync(l => l.Id == input.LibraryId && l.CompanyId == cid))
                return Results.BadRequest("Unknown library. The shirt and the photo library must belong to the same company.");
            if (!await db.ShirtImages.AnyAsync(i => i.ShirtId == input.ShirtId)) return Results.BadRequest("Upload reference photos of the shirt first.");
            var run = new InvestigationRun { ShirtId = input.ShirtId, LibraryId = input.LibraryId, Economy = input.Economy, OwnerId = uid, CompanyId = cid, StatusMessage = "Waiting to start..." };
            db.Runs.Add(run);
            await db.SaveChangesAsync();
            await queue.Writer.WriteAsync(run.Id);
            return Results.Ok(new { run.Id });
        });

        // Report builder: the user's chosen items, edited wording, provenance and signature for the final report.
        // The JSON is owned by the web app; the API just stores it per run.
        g.MapGet("/{id:int}/builder", async (int id, WornprintDbContext db, ClaimsPrincipal user) =>
        {
            var uid = user.Uid();
            var run = await db.Runs.AsNoTracking().Where(r => r.Id == id && db.MyCompanyIds(uid).Contains(r.CompanyId)).Select(r => new { r.ReportBuilderJson }).FirstOrDefaultAsync();
            if (run is null) return Results.NotFound();
            return Results.Content(run.ReportBuilderJson ?? "null", "application/json");
        });

        g.MapPut("/{id:int}/builder", async (int id, HttpRequest request, WornprintDbContext db, ClaimsPrincipal user) =>
        {
            var uid = user.Uid();
            var run = await db.Runs.FirstOrDefaultAsync(r => r.Id == id && db.MyCompanyIds(uid).Contains(r.CompanyId));
            if (run is null) return Results.NotFound();
            using var reader = new StreamReader(request.Body);
            var body = await reader.ReadToEndAsync();
            if (body.Length > 5_000_000) return Results.BadRequest("The report is too large to save (is the signature image very big?).");
            try { using var _ = JsonDocument.Parse(body); } catch (JsonException) { return Results.BadRequest("Invalid report builder data."); }
            run.ReportBuilderJson = body;
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        // Rewrites a finished report from its existing comparisons (one AI call): gives older reports the current
        // bullet points and wording without scanning or comparing anything again.
        g.MapPost("/{id:int}/rewrite-report", async (int id, WornprintDbContext db, InvestigationRunner runner, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var uid = user.Uid();
            var run = await db.Runs.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id && db.MyCompanyIds(uid).Contains(r.CompanyId), ct);
            if (run is null) return Results.NotFound();
            if (run.Status != RunStatus.Completed) return Results.BadRequest("Only a finished report can be rewritten.");
            var before = run.CostUsd;
            await runner.RewriteReportAsync(id, ct);
            var after = await db.Runs.AsNoTracking().Where(r => r.Id == id).Select(r => r.CostUsd).FirstAsync(ct);
            return Results.Ok(new { costUsd = after - before });
        });

        g.MapDelete("/{id:int}", async (int id, WornprintDbContext db, ClaimsPrincipal user) =>
        {
            var uid = user.Uid();
            var run = await db.Runs.FirstOrDefaultAsync(r => r.Id == id && db.MyCompanyIds(uid).Contains(r.CompanyId));
            if (run is null) return Results.NotFound();
            if (run.Status is not (RunStatus.Completed or RunStatus.Failed)) return Results.BadRequest("Run is still in progress.");
            await DeleteRunsAsync(db, db.Runs.Where(r => r.Id == id));
            return Results.NoContent();
        });

        // Everything the run page and the printable report need, in one call.
        g.MapGet("/{id:int}", async (int id, WornprintDbContext db, ClaimsPrincipal user) =>
        {
            var uid = user.Uid();
            var run = await db.Runs.Include(r => r.Shirt).Include(r => r.Library).AsNoTracking().FirstOrDefaultAsync(r => r.Id == id && db.MyCompanyIds(uid).Contains(r.CompanyId));
            if (run is null) return Results.NotFound();

            var features = await db.ShirtFeatures.Where(f => f.ShirtId == run.ShirtId).AsNoTracking().ToDictionaryAsync(f => f.Id);
            var comparisons = await db.Comparisons
                .Include(c => c.Sighting!).ThenInclude(s => s.SourceImage)
                .Include(c => c.Findings)
                .Where(c => c.Sighting!.RunId == id).AsNoTracking().ToListAsync();

            var verdictOrder = new[] { MatchVerdict.Match, MatchVerdict.ProbableMatch, MatchVerdict.Inconclusive, MatchVerdict.NotMatch };
            var items = comparisons
                .OrderBy(c => Array.IndexOf(verdictOrder, c.Verdict)).ThenByDescending(c => c.Score)
                .Select(c =>
                {
                    var img = c.Sighting!.SourceImage!;
                    return new
                    {
                        c.Id, c.Verdict, c.Score, c.ModelConfidence, c.AngleAndConditions, c.Assessment, c.ScoringExplanation,
                        c.Review, c.ReviewNote,
                        AdditionalObservations = JsonSerializer.Deserialize<List<AdditionalObservation>>(c.AdditionalObservationsJson,
                            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? [],
                        Image = new { img.Id, img.ExternalKey, img.Caption, img.EventName, img.EventDate, img.Credit, Event = InvestigationRunner.EventLabel(img) },
                        Sighting = new { c.Sighting.PositionInFrame, c.Sighting.ViewAngle, c.Sighting.SquadNumber, c.Sighting.NameOnBack, c.Sighting.ContextClues },
                        // Landmark areas on the match shirt, paired with the same areas on the reference shirt.
                        LandmarkRegions = LandmarkSet.Parse(c.Sighting.LandmarksJson)?.Regions().Select(r => new { r.Key, r.Label, Box = string.Join(",", r.Region) }),
                        Findings = c.Findings.OrderByDescending(f => Math.Abs(f.Weight)).Select(f =>
                        {
                            features.TryGetValue(f.ShirtFeatureId ?? 0, out var feat);
                            return new
                            {
                                f.ShirtFeatureId, f.Result, f.Certainty, f.Observation, f.Weight,
                                Category = feat?.Category, Permanence = feat?.Permanence, Distinctiveness = feat?.Distinctiveness,
                                FeatureDescription = feat?.Description, FeatureRegion = feat?.Region,
                                MatchBox = Boxes.Parse(f.MatchBox),
                                RefImageId = feat?.RefImageId, RefBox = Boxes.Parse(feat?.RefBox),
                            };
                        }),
                    };
                }).ToList();

            // Each game's combined verdict: its photos' evidence pooled detail by detail (see GameScorer).
            var games = comparisons
                .GroupBy(c => InvestigationRunner.EventLabel(c.Sighting!.SourceImage!))
                .Select(g => GameScorer.Score(g.Key, g.Select(c => new GamePhoto(c.Id, c.Verdict, c.Review,
                    c.Findings.Where(f => f.ShirtFeatureId is int id && features.ContainsKey(id))
                        .Select(f => new ScoredFinding(features[f.ShirtFeatureId!.Value], f.Result, f.Certainty, f.Observation)).ToList())).ToList()))
                .ToList();

            // A light candidate list so the run page can show sightings being processed live (compared ones with
            // their verdict, the rest still pending) while a run is comparing.
            var compBySighting = comparisons.ToDictionary(c => c.Sighting!.Id);
            var candidates = (await db.Sightings.Include(s => s.SourceImage)
                    .Where(s => s.RunId == id && s.IsCandidate).AsNoTracking().ToListAsync())
                .Select(s =>
                {
                    compBySighting.TryGetValue(s.Id, out var c);
                    var cimg = s.SourceImage!;
                    return new
                    {
                        SightingId = s.Id,
                        Image = new { cimg.Id, cimg.ExternalKey, Event = InvestigationRunner.EventLabel(cimg) },
                        s.PositionInFrame, s.ViewAngle, s.SquadNumber, s.NameOnBack,
                        Compared = c is not null,
                        Verdict = c?.Verdict,
                        Score = c?.Score,
                        ComparisonId = c?.Id,
                    };
                })
                .OrderByDescending(x => x.Compared).ThenByDescending(x => x.Score)
                .ToList();

            return Results.Ok(new
            {
                run.Id, run.CompanyId, run.Status, run.StatusMessage, run.Error, run.CreatedUtc, run.StartedUtc, run.FinishedUtc,
                run.TotalImages, run.ScannedImages, run.CandidateCount, run.ComparedCount, run.InputTokens, run.OutputTokens,
                run.ReusedScans, run.ReusedComparisons, run.Economy, run.PrescreenedOut, run.CostUsd, run.FailedScans,
                Shirt = new { run.Shirt!.Id, run.Shirt.Title, run.Shirt.Club, run.Shirt.Season, run.Shirt.KitType, run.Shirt.PlayerName, run.Shirt.SquadNumber, run.Shirt.NameOnBack, run.Shirt.FingerprintSummary },
                ShirtLandmarks = LandmarkSet.Parse(run.Shirt.LandmarksJson) is { ImageId: { } lmImage } lmSet
                    ? new { ImageId = lmImage, Regions = lmSet.Regions().Select(r => new { r.Key, r.Label, Box = string.Join(",", r.Region) }) }
                    : null,
                Library = new { run.Library!.Id, run.Library.Name, run.Library.Location },
                FeatureCount = features.Values.Count(f => !f.Archived && !f.Disabled),
                ReferenceImages = await db.ShirtImages.Where(i => i.ShirtId == run.ShirtId).OrderBy(i => i.View).ThenBy(i => i.Id)
                    .Select(i => new { i.Id, i.View, i.IsDefault, i.OriginalFileName }).ToListAsync(),
                Report = run.ReportJson is null ? null : JsonSerializer.Deserialize<ReportResult>(run.ReportJson),
                Comparisons = items,
                Games = games,
                Candidates = candidates,
            });
        });

        app.MapPut("/api/comparisons/{id:int}/review", async (int id, ReviewInput input, WornprintDbContext db, ClaimsPrincipal user) =>
        {
            var uid = user.Uid();
            var c = await db.Comparisons.Include(x => x.Sighting!).ThenInclude(s => s.Run).FirstOrDefaultAsync(x => x.Id == id);
            if (c is null || !await db.IsMemberAsync(uid, c.Sighting!.Run!.CompanyId)) return Results.NotFound();
            c.Review = input.Review;
            c.ReviewNote = input.Note;
            await db.SaveChangesAsync();
            return Results.NoContent();
        }).RequireAuthorization();
    }

    // ------------------------------------------------------------------ helpers
    private static async Task DeleteRunsAsync(WornprintDbContext db, IQueryable<InvestigationRun> runs)
    {
        var ids = await runs.Select(r => r.Id).ToListAsync();
        await db.FeatureFindings.Where(f => ids.Contains(f.Comparison!.Sighting!.RunId)).ExecuteDeleteAsync();
        await db.Comparisons.Where(c => ids.Contains(c.Sighting!.RunId)).ExecuteDeleteAsync();
        await db.Sightings.Where(s => ids.Contains(s.RunId)).ExecuteDeleteAsync();
        await db.ImageScans.Where(s => ids.Contains(s.RunId)).ExecuteDeleteAsync();
        await db.Runs.Where(r => ids.Contains(r.Id)).ExecuteDeleteAsync();
    }

    private static Shirt Apply(Shirt s, ShirtInput i)
    {
        s.Title = string.IsNullOrWhiteSpace(i.Title) ? "Untitled shirt" : i.Title.Trim();
        s.Club = Clean(i.Club); s.Season = Clean(i.Season); s.KitType = Clean(i.KitType); s.Manufacturer = Clean(i.Manufacturer);
        s.PlayerName = Clean(i.PlayerName); s.SquadNumber = Clean(i.SquadNumber); s.NameOnBack = Clean(i.NameOnBack); s.Notes = Clean(i.Notes);
        s.MatchOn = Wornprint.Core.MatchTargets.Normalize(i.MatchOn);
        return s;
    }

    private static ShirtFeature Apply(ShirtFeature f, FeatureInput i)
    {
        f.Category = i.Category; f.Permanence = i.Permanence; f.Region = i.Region.Trim(); f.Description = i.Description.Trim();
        f.Distinctiveness = Math.Clamp(i.Distinctiveness, 1, 5); f.BestViews = i.BestViews ?? ""; f.UserVerified = i.UserVerified; f.Disabled = i.Disabled;
        return f;
    }

    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static IResult NoCompany() => Results.BadRequest("You don't belong to a company yet. Create one, or ask a company admin to add you.");

    /// <summary>Turns a browser-supplied relative path into a safe one: no "..", no drive letters, no invalid characters.</summary>
    private static string SafeRelativePath(string? rel, string fallbackName)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var parts = (string.IsNullOrWhiteSpace(rel) ? fallbackName : rel)
            .Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries)
            .Select(p => new string(p.Select(c => invalid.Contains(c) ? '_' : c).ToArray()).Trim().TrimEnd('.'))
            .Where(p => p.Length > 0 && p != "." && p != "..")
            .ToList();
        if (parts.Count == 0) parts.Add($"{Guid.NewGuid():N}{Path.GetExtension(fallbackName)}");
        return Path.Combine([.. parts]);
    }

    /// <summary>photo.jpg -> photo (2).jpg if the name is already taken.</summary>
    private static string UniquePath(string path)
    {
        if (!File.Exists(path)) return path;
        var dir = Path.GetDirectoryName(path)!;
        var stem = Path.GetFileNameWithoutExtension(path);
        var ext = Path.GetExtension(path);
        for (var n = 2; ; n++)
        {
            var candidate = Path.Combine(dir, $"{stem} ({n}){ext}");
            if (!File.Exists(candidate)) return candidate;
        }
    }
}
