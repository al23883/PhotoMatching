using System.Text.Json.Serialization;
using Wornprint.Core;

namespace Wornprint.Core.Domain;

public enum RunStatus { Queued, Fingerprinting, Scanning, Comparing, Reporting, Completed, Failed }
