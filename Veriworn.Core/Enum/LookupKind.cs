using System.Text.Json.Serialization;
using Veriworn.Core.Models;

namespace Veriworn.Core.Enum;

// ---------------------------------------------------------------------------
// Admin-managed dropdown values (kit types, manufacturers, clubs and countries, competitions). Reference
// data only; code-coupled lists (feature categories, permanence, views) stay in code.
// ---------------------------------------------------------------------------

/// <summary>
/// The kinds of dropdown value. Stored as numbers, so <see cref="ClubCountry"/> (formerly "Club") keeps its rows:
/// it holds both clubs and national teams, told apart by <see cref="LookupValue.IsCountry"/>. New kinds go at the end.
/// </summary>
public enum LookupKind { KitType, Manufacturer, ClubCountry, Competition }
