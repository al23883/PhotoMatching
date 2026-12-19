namespace Wornprint.Core.Matching;

/// <summary>Which sides of the shirt something shows. <see cref="All"/>: not set, so it is compared with the whole shirt.</summary>
[Flags]
public enum CompareSide { None = 0, Front = 1, Back = 2, Left = 4, Right = 8, All = Front | Back | Left | Right }
