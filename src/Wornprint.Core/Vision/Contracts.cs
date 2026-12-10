using Wornprint.Core.Domain;

namespace Wornprint.Core.Vision;

// Response shapes for each pipeline stage. The JSON schemas below are sent as structured-output formats,
// so the model's reply is guaranteed to deserialise into these records.

// ---- Stage 1: fingerprint the physical shirt --------------------------------------------------------

public sealed record FingerprintResult(
    string Summary,
    KitIdentification Kit,
    List<FingerprintFeature> Features,
    string PhotographyGaps,
    FrontLandmarks? FrontLandmarks = null);

/// <summary>Where the fixed printed elements are on the best front reference photo (boxes in thousandths).</summary>
public sealed record FrontLandmarks(int ReferencePhoto, List<int> ManufacturerLogo, List<int> Crest, List<int> Sponsor);

public sealed record KitIdentification(
    string Club, string Season, string KitType, string Manufacturer, string SquadNumber, string NameOnBack, string? SleeveLength = null);

public sealed record FingerprintFeature(
    string Category, string Permanence, string Region, string Description,
    int Distinctiveness, List<string> BestViews, int ReferencePhoto, List<int> Box, string? Area = null);

// ---- Stage 2: scan a match photo for candidate sightings -------------------------------------------

public sealed record ScanResult(string ImageQuality, MatchContext Context, List<ScanSighting> Sightings);

public sealed record MatchContext(
    string TeamsOrKits, string CompetitionClues, string VenueClues, string DateOrTimeClues,
    string WeatherAndPitch, string MatchPhase);

public sealed record ScanSighting(
    string PositionInFrame, string KitDescription, string SquadNumber, string NameOnBack,
    string ViewAngle, int Visibility, string KitMatchesTarget, string IdentityMatchesTarget, List<int>? ShirtBox = null,
    List<int>? LogoBox = null, List<int>? CrestBox = null, List<int>? SponsorBox = null, string? SleeveLength = null);

// ---- Stage 3: detailed comparison of one sighting against the fingerprint --------------------------

public sealed record CompareResult(
    string SightingConfirmed,
    string ReferenceSleeveLength,
    string ObservedSleeveLength,
    string AngleAndConditions,
    List<CompareFinding> Findings,
    List<AdditionalObservation> AdditionalObservations,
    string OverallAssessment,
    string Confidence);

public sealed record CompareFinding(int FeatureNumber, string Result, string Certainty, string Observation, List<int>? Box = null);

public sealed record AdditionalObservation(string Category, string Region, string Description);

// ---- Fine check: the shortlisted photos, side by side with the reference at the same scale ------------

/// <summary>Where the logo, crest and sponsor are on a close-up of the player's shirt (thousandths of that close-up).</summary>
public sealed record LocateResult(List<int> LogoBox, List<int> CrestBox, List<int> SponsorBox);

public sealed record FineCheckResult(List<FineCheckFinding> Findings, string Summary);

/// <param name="Result">Same, Different or CantTell.</param>
/// <param name="ReferencePoint">The exact point on the reference: which band or shape touches which part of which letter or outline.</param>
/// <param name="MatchPoint">The same band or shape on the match shirt, described the same way.</param>
public sealed record FineCheckFinding(int FeatureNumber, string Result, string Certainty, string ReferencePoint, string MatchPoint);

// ---- Economy pre-screen: a quick look at the paired pattern close-ups -------------------------------

public sealed record PrescreenResult(string SameShirt, string Reason);

// ---- Stage 4: the written report --------------------------------------------------------------------

public sealed record ReportResult(
    string Headline,
    string Conclusion,
    List<ReportEvent> Events,
    List<string> Caveats,
    List<string> RecommendedNextSteps,
    // Short bullet points for the web view, each with a fuller explanation behind it. Null on older reports.
    List<ReportPoint>? Summary = null);

public sealed record ReportEvent(
    string EventLabel, string Confidence, string Reasoning, List<int> SupportingImageIds, List<int> ConflictingImageIds,
    List<ReportPoint>? KeyPoints = null, string? Game = null, MatchVerdict? Verdict = null, int? Score = null);

/// <summary>A one-line bullet point and the paragraph shown when it is clicked.</summary>
public sealed record ReportPoint(string Point, string Detail);

public static class Schemas
{
    private const string Categories =
        """["NamePlacement","NumberPlacement","LetteringDefect","BadgeOrCrest","SponsorPrint","SleevePatch","PatternAlignment","SeamOrStitching","Crease","MudOrStain","DamageOrRepair","FabricWear","CollarOrCuff","Other"]""";
    private const string Views = """["Front","Back","Left","Right","Sleeve","Collar"]""";
    private const string Areas =
        """["CrestPlacement","FrontSponsorPlacement","BackSponsorPlacement","SleeveSponsorAndPatchPlacement","NameAndNumberPrint","FabricPattern","RipsPullsAndHoles","DamagedOrPeelingPrint","MudAndStains","KitDesign","NotCompared"]""";

    public static readonly string Fingerprint = $$"""
    {
      "type": "object",
      "additionalProperties": false,
      "required": ["summary","kit","features","photographyGaps","frontLandmarks"],
      "properties": {
        "summary": { "type": "string" },
        "kit": {
          "type": "object",
          "additionalProperties": false,
          "required": ["club","season","kitType","manufacturer","squadNumber","nameOnBack","sleeveLength"],
          "properties": {
            "club": { "type": "string" }, "season": { "type": "string" }, "kitType": { "type": "string" },
            "manufacturer": { "type": "string" }, "squadNumber": { "type": "string" }, "nameOnBack": { "type": "string" },
            "sleeveLength": { "type": "string", "enum": ["Short","Long","Unknown"] }
          }
        },
        "features": {
          "type": "array",
          "items": {
            "type": "object",
            "additionalProperties": false,
            "required": ["category","area","permanence","region","description","distinctiveness","bestViews","referencePhoto","box"],
            "properties": {
              "category": { "type": "string", "enum": {{Categories}} },
              "area": { "type": "string", "enum": {{Areas}} },
              "permanence": { "type": "string", "enum": ["Permanent","SemiPermanent","MatchSpecific"] },
              "region": { "type": "string" },
              "description": { "type": "string" },
              "distinctiveness": { "type": "integer" },
              "bestViews": { "type": "array", "items": { "type": "string", "enum": {{Views}} } },
              "referencePhoto": { "type": "integer" },
              "box": { "type": "array", "items": { "type": "integer" } }
            }
          }
        },
        "photographyGaps": { "type": "string" },
        "frontLandmarks": {
          "type": "object",
          "additionalProperties": false,
          "required": ["referencePhoto","manufacturerLogo","crest","sponsor"],
          "properties": {
            "referencePhoto": { "type": "integer" },
            "manufacturerLogo": { "type": "array", "items": { "type": "integer" } },
            "crest": { "type": "array", "items": { "type": "integer" } },
            "sponsor": { "type": "array", "items": { "type": "integer" } }
          }
        }
      }
    }
    """;

    public static readonly string Scan = """
    {
      "type": "object",
      "additionalProperties": false,
      "required": ["imageQuality","context","sightings"],
      "properties": {
        "imageQuality": { "type": "string", "enum": ["Poor","Fair","Good","Excellent"] },
        "context": {
          "type": "object",
          "additionalProperties": false,
          "required": ["teamsOrKits","competitionClues","venueClues","dateOrTimeClues","weatherAndPitch","matchPhase"],
          "properties": {
            "teamsOrKits": { "type": "string" }, "competitionClues": { "type": "string" },
            "venueClues": { "type": "string" }, "dateOrTimeClues": { "type": "string" },
            "weatherAndPitch": { "type": "string" }, "matchPhase": { "type": "string" }
          }
        },
        "sightings": {
          "type": "array",
          "items": {
            "type": "object",
            "additionalProperties": false,
            "required": ["positionInFrame","kitDescription","squadNumber","nameOnBack","viewAngle","visibility","sleeveLength","kitMatchesTarget","identityMatchesTarget","shirtBox","logoBox","crestBox","sponsorBox"],
            "properties": {
              "positionInFrame": { "type": "string" },
              "kitDescription": { "type": "string" },
              "squadNumber": { "type": "string" },
              "nameOnBack": { "type": "string" },
              "viewAngle": { "type": "string", "enum": ["Front","Back","Left","Right","FrontThreeQuarter","BackThreeQuarter","Partial"] },
              "visibility": { "type": "integer" },
              "sleeveLength": { "type": "string", "enum": ["Short","ShortWithBaseLayer","Long","Unknown"] },
              "kitMatchesTarget": { "type": "string", "enum": ["Yes","Possibly","No"] },
              "identityMatchesTarget": { "type": "string", "enum": ["Yes","No","NotVisible"] },
              "shirtBox": { "type": "array", "items": { "type": "integer" } },
              "logoBox": { "type": "array", "items": { "type": "integer" } },
              "crestBox": { "type": "array", "items": { "type": "integer" } },
              "sponsorBox": { "type": "array", "items": { "type": "integer" } }
            }
          }
        }
      }
    }
    """;

    public static readonly string Compare = $$"""
    {
      "type": "object",
      "additionalProperties": false,
      "required": ["sightingConfirmed","referenceSleeveLength","observedSleeveLength","angleAndConditions","findings","additionalObservations","overallAssessment","confidence"],
      "properties": {
        "sightingConfirmed": { "type": "string", "enum": ["Yes","No","Unsure"] },
        "referenceSleeveLength": { "type": "string", "enum": ["Short","Long","Unknown"] },
        "observedSleeveLength": { "type": "string", "enum": ["Short","ShortWithBaseLayer","Long","Unknown"] },
        "angleAndConditions": { "type": "string" },
        "findings": {
          "type": "array",
          "items": {
            "type": "object",
            "additionalProperties": false,
            "required": ["featureNumber","result","certainty","observation","box"],
            "properties": {
              "featureNumber": { "type": "integer" },
              "result": { "type": "string", "enum": ["Consistent","Inconsistent","NotVisible"] },
              "certainty": { "type": "string", "enum": ["Low","Medium","High"] },
              "observation": { "type": "string" },
              "box": { "type": "array", "items": { "type": "integer" } }
            }
          }
        },
        "additionalObservations": {
          "type": "array",
          "items": {
            "type": "object",
            "additionalProperties": false,
            "required": ["category","region","description"],
            "properties": {
              "category": { "type": "string", "enum": {{Categories}} },
              "region": { "type": "string" },
              "description": { "type": "string" }
            }
          }
        },
        "overallAssessment": { "type": "string" },
        "confidence": { "type": "string", "enum": ["VeryLow","Low","Medium","High","VeryHigh"] }
      }
    }
    """;

    public static readonly string Prescreen = """
    {
      "type": "object",
      "additionalProperties": false,
      "required": ["sameShirt","reason"],
      "properties": {
        "sameShirt": { "type": "string", "enum": ["Likely","Possible","Unlikely"] },
        "reason": { "type": "string" }
      }
    }
    """;

    public static readonly string Report = """
    {
      "type": "object",
      "additionalProperties": false,
      "required": ["headline","summary","conclusion","events","caveats","recommendedNextSteps"],
      "properties": {
        "headline": { "type": "string" },
        "summary": {
          "type": "array",
          "items": {
            "type": "object",
            "additionalProperties": false,
            "required": ["point","detail"],
            "properties": { "point": { "type": "string" }, "detail": { "type": "string" } }
          }
        },
        "conclusion": { "type": "string" },
        "events": {
          "type": "array",
          "items": {
            "type": "object",
            "additionalProperties": false,
            "required": ["eventLabel","confidence","keyPoints","reasoning","supportingImageIds","conflictingImageIds"],
            "properties": {
              "eventLabel": { "type": "string" },
              "confidence": { "type": "string", "enum": ["Confirmed","Strong","Moderate","Weak","Excluded"] },
              "keyPoints": {
                "type": "array",
                "items": {
                  "type": "object",
                  "additionalProperties": false,
                  "required": ["point","detail"],
                  "properties": { "point": { "type": "string" }, "detail": { "type": "string" } }
                }
              },
              "reasoning": { "type": "string" },
              "supportingImageIds": { "type": "array", "items": { "type": "integer" } },
              "conflictingImageIds": { "type": "array", "items": { "type": "integer" } }
            }
          }
        },
        "caveats": { "type": "array", "items": { "type": "string" } },
        "recommendedNextSteps": { "type": "array", "items": { "type": "string" } }
      }
    }
    """;

    public static readonly string Locate = """
    {
      "type": "object",
      "additionalProperties": false,
      "required": ["logoBox","crestBox","sponsorBox"],
      "properties": {
        "logoBox": { "type": "array", "items": { "type": "integer" } },
        "crestBox": { "type": "array", "items": { "type": "integer" } },
        "sponsorBox": { "type": "array", "items": { "type": "integer" } }
      }
    }
    """;

    public static readonly string FineCheck = """
    {
      "type": "object",
      "additionalProperties": false,
      "required": ["findings","summary"],
      "properties": {
        "findings": {
          "type": "array",
          "items": {
            "type": "object",
            "additionalProperties": false,
            "required": ["featureNumber","result","certainty","referencePoint","matchPoint"],
            "properties": {
              "featureNumber": { "type": "integer" },
              "result": { "type": "string", "enum": ["Same","Different","CantTell"] },
              "certainty": { "type": "string", "enum": ["Low","Medium","High"] },
              "referencePoint": { "type": "string" },
              "matchPoint": { "type": "string" }
            }
          }
        },
        "summary": { "type": "string" }
      }
    }
    """;
}
