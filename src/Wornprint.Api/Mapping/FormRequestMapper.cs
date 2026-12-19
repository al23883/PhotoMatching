using Wornprint.Services.Models.Companies;
using Wornprint.Services.Models.Files;
using Wornprint.Services.Models.Libraries;
using Wornprint.Services.Models.Profile;
using Wornprint.Services.Models.ShirtImages;

namespace Wornprint.Api.Mapping;

/// <summary>Turns multipart form posts (file uploads) into service requests, using the field names the web app sends.</summary>
public static class FormRequestMapper
{
    public static ApiUploadShirtImagesRequest ToUploadShirtImagesRequest(this IFormCollection form) =>
        new(form["view"], form["notes"], form.Files);

    public static ApiUploadShirtDocumentsRequest ToUploadShirtDocumentsRequest(this IFormCollection form) =>
        new(form["description"], form.Files);

    public static ApiUploadLibraryRequest ToUploadLibraryRequest(this IFormCollection form) =>
        new(form["name"], form.Files);

    /// <summary>Each file's relative path is in the "paths" field, in the same order as the files.</summary>
    public static ApiLibraryFilesRequest ToLibraryFilesRequest(this IFormCollection form) =>
        new(form.Files, form["paths"].ToArray(), form["views"].ToArray());

    /// <summary>The background is removed unless "removeBackground" is "false"; the signature becomes the default only when "isDefault" is "true".</summary>
    public static ApiAddSignatureRequest ToAddSignatureRequest(this IFormCollection form) => new(
        form["drawn"].ToString(),
        form.Files.FirstOrDefault(),
        form["removeBackground"].ToString() != "false",
        form["isDefault"].ToString() == "true",
        form["label"],
        form["signerName"],
        form["signerRole"]);

    public static ApiUploadLogoRequest ToUploadLogoRequest(this IFormCollection form) =>
        new(form.Files.FirstOrDefault());
}
