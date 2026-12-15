using System.Text.Json.Serialization;
using Wornprint.Core;

namespace Wornprint.Core.Domain;

public enum FingerprintStatus { None, Building, Ready, Failed }
