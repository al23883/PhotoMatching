using System.Text.Json.Serialization;
using Wornprint.Core;

namespace Wornprint.Core.Domain;

/// <summary>
/// Where a library's photos come from. Folder: copied in from a folder on this computer each time it is indexed.
/// Uploaded: sent from the browser straight into the database. GettyImages: not wired up yet.
/// </summary>
public enum LibraryKind { Folder, GettyImages, Uploaded }
