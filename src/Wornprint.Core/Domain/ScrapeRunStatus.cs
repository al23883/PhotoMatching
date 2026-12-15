namespace Wornprint.Core.Domain;

/// <summary>Where a spider run has got to. Blocked means the site refused us (403, repeated 429s, a challenge page) and the run stopped.</summary>
public enum ScrapeRunStatus { Running, Stopped, Completed, Blocked, Failed }
