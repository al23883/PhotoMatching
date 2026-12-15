using System.Text.Json.Serialization;
using Wornprint.Core;

namespace Wornprint.Core.Domain;

// Detail and Sleeve are no longer offered for new photos but are kept so photos already tagged with them still load.
public enum ShirtView { Front, Back, Left, Right, Detail, Sleeve, Collar, ClubBadge, ManufacturerLogo, Sponsor, LeftSleeve, RightSleeve }
