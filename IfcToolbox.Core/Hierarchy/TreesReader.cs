using System.Linq;
using Xbim.Common;
using Xbim.Ifc4.Interfaces;

namespace IfcToolbox.Core.Hierarchy
{
    public class TreesReader
    {
        public static SpatialTrees GetSpatialTrees(IModel model)
        {
            var result = new SpatialTrees();
            static void AddIfPresent(System.Collections.Generic.ICollection<HierarchyNode> list, HierarchyNode node)
            {
                if (node != null)
                    list.Add(node);
            }

            AddIfPresent(result.FullNodes, HierarchyReader.GetFullHierarchy(model));
            result.TypedNodes.AddRange(HierarchyReader.GetTypedHierarchy(model).Children);
            AddIfPresent(result.SiteNodes, HierarchyReader.GetSpatialHierarchy(model, "IfcSite"));
            AddIfPresent(result.BuildingNodes, HierarchyReader.GetSpatialHierarchy(model, "IfcBuilding"));
            AddIfPresent(result.LevelNodes, HierarchyReader.GetSpatialHierarchy(model, "IfcBuildingStorey"));

            // IFC 4.3 only; left empty for older schemas so the UI can hide the options.
            if (Facilities.AllFacilities(model).Any())
                AddIfPresent(result.FacilityNodes, HierarchyReader.GetSpatialHierarchy(model, Facilities.IsFacility));
            if (Facilities.AllFacilityParts(model).Any())
                AddIfPresent(result.FacilityPartNodes, HierarchyReader.GetSpatialHierarchy(model,
                    o => !(o is IIfcSpatialStructureElement)));
            return result;
        }

        public static SpatialTrees GetOnlyTypedNodes(IModel model, bool includeIfcSpace)
        {
            var result = new SpatialTrees();
            result.TypedNodes.AddRange(HierarchyReader.GetTypedHierarchy(model, includeIfcSpace).Children);
            return result;
        }
    }
}
