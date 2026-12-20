using Veriworn.Core.Models;

namespace Veriworn.Core.Enum;

public enum StoredFileKind
{
    /// <summary>A reference photo of a shirt (<see cref="ShirtImage"/>).</summary>
    ShirtPhoto,
    /// <summary>A document about a shirt: provenance letter, signed statement, auction record and so on.</summary>
    ShirtDocument,
    /// <summary>A match photo in a photo library (<see cref="SourceImage"/>).</summary>
    LibraryPhoto,
    CompanyLogo,
    /// <summary>A saved signature of a person.</summary>
    UserSignature,
    /// <summary>The signature copied onto an issued report, so it never changes afterwards.</summary>
    ReportSignature,
}
