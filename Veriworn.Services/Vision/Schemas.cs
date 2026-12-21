namespace Veriworn.Services.Vision;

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
            "required": ["category","area","permanence","region","description","distinctiveness","bestViews","referencePhoto","boxIn","box"],
            "properties": {
              "category": { "type": "string", "enum": {{Categories}} },
              "area": { "type": "string", "enum": {{Areas}} },
              "permanence": { "type": "string", "enum": ["Permanent","SemiPermanent","MatchSpecific"] },
              "region": { "type": "string" },
              "description": { "type": "string" },
              "distinctiveness": { "type": "integer" },
              "bestViews": { "type": "array", "items": { "type": "string", "enum": {{Views}} } },
              "referencePhoto": { "type": "integer" },
              "boxIn": { "type": "string" },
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
      "required": ["sightingConfirmed","referenceSleeveLength","observedSleeveLength","poppyOnShirt","poppyInPhoto","angleAndConditions","findings","additionalObservations","overallAssessment","confidence"],
      "properties": {
        "sightingConfirmed": { "type": "string", "enum": ["Yes","No","Unsure"] },
        "referenceSleeveLength": { "type": "string", "enum": ["Short","Long","Unknown"] },
        "observedSleeveLength": { "type": "string", "enum": ["Short","ShortWithBaseLayer","Long","Unknown"] },
        "poppyOnShirt": { "type": "string", "enum": ["Yes","No","Unsure"] },
        "poppyInPhoto": { "type": "string", "enum": ["Yes","No","Unsure"] },
        "angleAndConditions": { "type": "string" },
        "findings": {
          "type": "array",
          "items": {
            "type": "object",
            "additionalProperties": false,
            "required": ["featureNumber","result","certainty","observation","boxIn","box"],
            "properties": {
              "featureNumber": { "type": "integer" },
              "result": { "type": "string", "enum": ["Consistent","Inconsistent","NotVisible"] },
              "certainty": { "type": "string", "enum": ["Low","Medium","High"] },
              "observation": { "type": "string" },
              "boxIn": { "type": "string" },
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

    public static readonly string RewriteFinding = """
    {
      "type": "object",
      "additionalProperties": false,
      "required": ["text","supported"],
      "properties": {
        "text": { "type": "string" },
        "supported": { "type": "boolean" }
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
