namespace Veriworn.Tests.Support;

/// <summary>The ids of what one company has.</summary>
public sealed record Holdings(int Company, string Slug, string Name, int Shirt, int ShirtImage, int SourceImage, int Library, int Folder, int Run, int Comparison,
    int Feature, int Document, int ShirtFile, int LibraryFile, long AiLog, string Reference, int Signature = 0, string Member = "");
