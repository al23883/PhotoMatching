namespace Wornprint.Core.Grading;

/// <summary>The seven pre-checks of spec section 2, in the spec's order. Any No stops the process for human review.</summary>
public enum PreCheck
{
    ClubOrCountry, SeasonAndKit, ManufacturerAndDesign, SleeveLength, NameAndNumber, CompetitionPatches, OneOffPrints,
}
