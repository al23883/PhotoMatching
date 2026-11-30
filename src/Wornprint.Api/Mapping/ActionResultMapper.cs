using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using Wornprint.Services.Models.Common;

namespace Wornprint.Api.Mapping;

/// <summary>Turns service results into HTTP responses.</summary>
public static class ActionResultMapper
{
    /// <summary>204 No Content on success, otherwise the error's status.</summary>
    public static ActionResult ToActionResult(this ControllerBase c, ServiceResult result) =>
        result.Succeeded ? c.NoContent() : c.ToActionResult(result.Error!);

    /// <summary>200 OK with the value on success, otherwise the error's status.</summary>
    public static ActionResult<T> ToActionResult<T>(this ControllerBase c, ServiceResult<T> result) =>
        result.Succeeded ? c.Ok(result.Value) : c.ToActionResult(result.Error!);

    /// <summary>The file (from disk or memory) on success, otherwise the error's status.</summary>
    public static ActionResult ToFileResult(this ControllerBase c, ServiceResult<ApiFileResponse> result)
    {
        if (!result.Succeeded) return c.ToActionResult(result.Error!);
        var file = result.Value!;
        if (file.NoCache) c.Response.Headers.CacheControl = "private, no-cache";
        FileResult response = file.PhysicalPath is not null
            ? c.PhysicalFile(file.PhysicalPath, file.ContentType)
            : c.File(file.Content!, file.ContentType);
        if (file.ETag is not null) response.EntityTag = new EntityTagHeaderValue($"\"{file.ETag}\"");
        if (file.DownloadName is not null) response.FileDownloadName = file.DownloadName;
        return response;
    }

    public static ActionResult ToActionResult(this ControllerBase c, ServiceError error) => error.Kind switch
    {
        ServiceErrorKind.NotFound => error.Message is null ? c.NotFound() : c.NotFound(error.Message),
        ServiceErrorKind.BadRequest => c.BadRequest(error.Message),
        ServiceErrorKind.Forbidden => c.Forbid(),
        ServiceErrorKind.Unauthorized => c.Unauthorized(),
        ServiceErrorKind.Problem => c.Problem(detail: error.Message, statusCode: StatusCodes.Status400BadRequest),
        _ => c.StatusCode(StatusCodes.Status500InternalServerError),
    };
}
