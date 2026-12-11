using System;
using System.Collections.Generic;

namespace Wildhaven
{
    /// <summary>What a marker on the map stands for.</summary>
    public enum MarkerKind { Camp, Fire, Shelter, Crate }

    /// <summary>One thing worth showing on the map, at a place in the world.</summary>
    public readonly struct MapMarker
    {
        public readonly MarkerKind Kind;
        public readonly float X,Z;

        public MapMarker(MarkerKind kind,float x,float z)
        {
            Kind=kind;
            X=x;
            Z=z;
        }
    }

    /// <summary>
    /// Decides what the minimap and the full map mark: the camp plot, every campfire and crate,
    /// and each shelter (a group of roof panels close together, marked at their middle), and
    /// where the current step of the quest wants the survivor to go.
    /// </summary>
    public static class MapMarkers
    {
        /// <summary>Roof panels this close (metres) belong to the same shelter.</summary>
        public const float ShelterSpan=6;

        /// <summary>Fills <paramref name="markers"/> with everything to show, the camp first.</summary>
        public static void Collect(SurvivalRules rules,List<MapMarker> markers)
        {
            markers.Clear();
            markers.Add(new MapMarker(MarkerKind.Camp,IslandShape.CampX,IslandShape.CampZ));
            int firstShelter=markers.Count;
            var counts=new List<int>();
            foreach(var piece in rules.Structures)
            {
                var definition=PieceCatalog.Get((PieceKind)piece.kind);
                if(definition.Warms)markers.Add(new MapMarker(MarkerKind.Fire,piece.x,piece.z));
                else if(definition.Stores)markers.Add(new MapMarker(MarkerKind.Crate,piece.x,piece.z));
                else if(definition.Shelters)AddToShelter(markers,counts,firstShelter,piece.x,piece.z);
            }
        }

        // Joins a roof panel to the shelter whose middle is within reach, moving that middle; or starts a new shelter.
        static void AddToShelter(List<MapMarker> markers,List<int> counts,int first,float x,float z)
        {
            int shelter=0;
            for(int i=first;i<markers.Count;i++)
            {
                var marker=markers[i];
                if(marker.Kind!=MarkerKind.Shelter)continue;
                if((marker.X-x)*(marker.X-x)+(marker.Z-z)*(marker.Z-z)<=ShelterSpan*ShelterSpan)
                {
                    int count=counts[shelter]+1;
                    counts[shelter]=count;
                    markers[i]=new MapMarker(MarkerKind.Shelter,marker.X+(x-marker.X)/count,marker.Z+(z-marker.Z)/count);
                    return;
                }
                shelter++;
            }
            markers.Add(new MapMarker(MarkerKind.Shelter,x,z));
            counts.Add(1);
        }

        /// <summary>
        /// Where the current quest step is done, if it is done at a place: building the shelter
        /// and the fire at the camp, surviving the night at the shelter (or the camp, while there is none).
        /// </summary>
        public static bool Goal(QuestProgress quest,List<MapMarker> markers,out float x,out float z)
        {
            x=IslandShape.CampX;
            z=IslandShape.CampZ;
            if(quest.Finished)return false;
            switch(quest.Step)
            {
                case QuestStep.Shelter:
                case QuestStep.Fire:
                    return true;
                case QuestStep.Survive:
                    foreach(var marker in markers)
                        if(marker.Kind==MarkerKind.Shelter){x=marker.X;z=marker.Z;break;}
                    return true;
                default:
                    return false;
            }
        }
    }
}
