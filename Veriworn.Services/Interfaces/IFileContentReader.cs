namespace Veriworn.Services.Interfaces;

/// <summary>Reads a stored file's bytes by its id, for the image pipeline. Null when there is no such file.</summary>
public interface IFileContentReader
{
    byte[]? Read(int fileId);
}
