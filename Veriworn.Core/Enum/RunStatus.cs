using System.Text.Json.Serialization;

namespace Veriworn.Core.Enum;

public enum RunStatus { Queued, Fingerprinting, Scanning, Comparing, Reporting, Completed, Failed }
