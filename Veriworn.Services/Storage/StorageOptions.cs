namespace Veriworn.Services.Storage;

public class StorageOptions
{
    public const string Section = "Storage";
    /// <summary>
    /// Where uploaded photos used to be kept on disk (relative paths are resolved from the API content root). Files are
    /// now kept in the database; this is only read once, to copy old photos in (LegacyFileImporter).
    /// </summary>
    public string Root { get; set; } = "App_Data";
}
