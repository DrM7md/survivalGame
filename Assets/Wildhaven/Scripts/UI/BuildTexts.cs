using System;
using System.Collections.Generic;
using Wildhaven.Localization;

namespace Wildhaven
{
    /// <summary>Which UI text belongs to each building piece and to each reason a piece cannot be placed.</summary>
    public static class BuildTexts
    {
        public static TextId Name(PieceKind kind)
        {
            switch(kind)
            {
                case PieceKind.Foundation: return TextId.PieceFoundation;
                case PieceKind.Wall: return TextId.PieceWall;
                case PieceKind.Doorway: return TextId.PieceDoorway;
                case PieceKind.Roof: return TextId.PieceRoof;
                case PieceKind.Pillar: return TextId.PiecePillar;
                case PieceKind.Beam: return TextId.PieceBeam;
                case PieceKind.Campfire: return TextId.PieceCampfire;
                case PieceKind.Bed: return TextId.PieceBed;
                default: throw new ArgumentOutOfRangeException(nameof(kind),kind,null);
            }
        }

        /// <summary>The reason as logical text; a piece that costs too much lists what is still missing.</summary>
        public static string Issue(PlacementIssue issue,PieceKind kind,Inventory bag)
        {
            switch(issue)
            {
                case PlacementIssue.OutOfReach: return Loc.Get(TextId.IssueReach);
                case PlacementIssue.OutOfWorld:
                case PlacementIssue.InWater: return Loc.Get(TextId.IssueWater);
                case PlacementIssue.Uneven: return Loc.Get(TextId.IssueUneven);
                case PlacementIssue.Overlap: return Loc.Get(TextId.IssueOverlap);
                case PlacementIssue.NeedsSupport: return Loc.Get(TextId.IssueSupport);
                case PlacementIssue.Blocked: return Loc.Get(TextId.IssueBlocked);
                case PlacementIssue.LimitReached: return Loc.Get(TextId.IssueLimit);
                case PlacementIssue.CannotAfford: return Loc.Format(TextId.IssueCost,ResourceTexts.List(Missing(kind,bag)));
                default: throw new ArgumentOutOfRangeException(nameof(issue),issue,null);
            }
        }

        static List<ItemAmount> Missing(PieceKind kind,Inventory bag)
        {
            var missing=new List<ItemAmount>();
            foreach(var entry in PieceCatalog.Get(kind).Cost)
            {
                int lacking=entry.Amount-bag.Count(entry.Item);
                if(lacking>0)missing.Add(new ItemAmount(entry.Item,lacking));
            }
            return missing;
        }
    }
}
