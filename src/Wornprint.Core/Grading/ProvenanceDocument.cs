namespace Wornprint.Core.Grading;

/// <summary>What counts as documented provenance (spec section 1). A customer's word alone is not on this list.</summary>
public enum ProvenanceDocument
{
    Letter, SignedStatement, ClubOrKitStaffRecord, AuctionRecordWithHistory, PhotoOfPlayerWithShirt,
}
