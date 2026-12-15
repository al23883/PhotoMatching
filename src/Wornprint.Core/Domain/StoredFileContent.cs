namespace Wornprint.Core.Domain;

/// <summary>The bytes of a <see cref="StoredFile"/>, in their own table so file lists stay light.</summary>
public class StoredFileContent
{
    public int FileId { get; set; }
    public byte[] Data { get; set; } = [];
}
