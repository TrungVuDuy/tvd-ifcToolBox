using System.Collections.Generic;
using System.Linq;
using Xbim.Common;
using Xbim.Ifc4.Interfaces;

namespace IfcToolbox.Core.Hierarchy
{
    public class HierarchyReader
    {
        /// <summary>
        /// GetFullHierarchy
        /// </summary>
        public static HierarchyNode GetFullHierarchy(IModel model, bool organiseProductByType = true, bool ifcSpaceAsType = true)
        {
            return GetFullHierarchy(model.Instances.FirstOrDefault<IIfcProject>(), organiseProductByType, ifcSpaceAsType);
        }
        private static HierarchyNode GetFullHierarchy(IIfcObjectDefinition objectDef, bool organiseProductByType = true, bool ifcSpaceAsType = true)
        {
            if (objectDef == null)
                return null;
            var node = new HierarchyNode(GetProductName(objectDef), objectDef.EntityLabel.ToString(), objectDef.GetType().Name, true);
            //only spatial elements can contain building elements
            var spatialElement = objectDef as IIfcSpatialStructureElement;
            if (spatialElement != null)
            {
                //using IfcRelContainedInSpatialElement to get contained elements
                var containedElements = spatialElement.ContainsElements.SelectMany(rel => rel.RelatedElements).ToList();
                if (ifcSpaceAsType)
                    containedElements.AddRange(GetIfcProductsInIfcSpace(objectDef));

                if (organiseProductByType)
                {
                    var groups = containedElements.GroupBy(x => x.ExpressType.Name);
                    foreach (var group in groups)
                    {
                        var typeNode = new HierarchyNode(group.Key, group.Key + spatialElement.EntityLabel.ToString(), GetEntityCountText(group), true, organiseProductByType);
                        foreach (var product in group.ToList())
                        {
                            var childNode = new HierarchyNode(GetProductName(product), product.EntityLabel.ToString(), product.GetType().Name);
                            childNode.AddParentId(typeNode.Id);
                            typeNode.Children.Add(childNode);
                        }
                        typeNode.AddParentId(node.Id);
                        node.Children.Add(typeNode);
                    }
                }
                else
                {
                    foreach (var element in containedElements)
                    {
                        var childNode = new HierarchyNode(GetProductName(element), element.EntityLabel.ToString(), element.GetType().Name);
                        childNode.AddParentId(node.Id);
                        node.Children.Add(childNode);
                    }
                }
            }
            //using IfcRelAggregares to get spatial decomposition of spatial structure elements
            foreach (var item in objectDef.IsDecomposedBy.SelectMany(r => r.RelatedObjects))
            {
                if (ifcSpaceAsType)
                    if (item is IIfcSpace)
                        continue;

                var nextLevelNode = GetFullHierarchy(item, organiseProductByType, ifcSpaceAsType);
                if (nextLevelNode != null)
                {
                    nextLevelNode.AddParentId(node.Id);
                    node.Children.Add(nextLevelNode);
                }
            }
            return node;
        }

        /// <summary>
        /// GetTypedHierarchy
        /// </summary>
        public static HierarchyNode GetTypedHierarchy(IModel model, bool includeIfcSpace = false)
        {
            var project = model.Instances.FirstOrDefault<IIfcProject>();
            var rootName = project?.ExpressType.Name ?? "IfcProject";
            var projectNode = new HierarchyNode(rootName, rootName, null, true);
            var products = model.Instances.OfType<IIfcProduct>().Where(x => !(x is IIfcSpatialStructureElement));
            var groups = products.GroupBy(x => x.ExpressType.Name);
            foreach (var group in groups)
            {
                if (!group.ToList().Any())
                    continue;
                var node = new HierarchyNode(group.Key, group.Key, GetEntityCountText(group), true, true);
                var subGroups = group.ToList()
                    .Where(x => x.ObjectType.HasValue && x.ObjectType.Value.Value != null)
                    .GroupBy(x => x.ObjectType.Value);
                if (!subGroups.Any())
                    continue;
                foreach (var subGroup in subGroups)
                {
                    var subNode = new HierarchyNode(subGroup.Key, subGroup.Key, GetEntityCountText(subGroup));
                    subNode.AddParentId(node.Id);
                    node.Children.Add(subNode);
                }
                node.AddParentId(projectNode.Id);
                projectNode.Children.Add(node);
            }
            if (includeIfcSpace)
            {
                var ifcSpaces = model.Instances.OfType<IIfcSpace>().ToList();
                if (ifcSpaces.Any())
                {
                    var firstSpace = ifcSpaces.First();
                    var node = new HierarchyNode(firstSpace.ExpressType.Name, firstSpace.ExpressType.Name, GetEntityCountText(ifcSpaces), true, true);
                    foreach (var ifcSpace in ifcSpaces)
                    {
                        var spaceLabel = !string.IsNullOrEmpty(ifcSpace.LongName) ? (string)ifcSpace.LongName : GetProductName(ifcSpace);
                        var subNode = new HierarchyNode(spaceLabel, spaceLabel);
                        subNode.AddParentId(node.Id);
                        node.Children.Add(subNode);
                    }
                    node.AddParentId(projectNode.Id);
                    projectNode.Children.Add(node);
                }
            }
            return projectNode;
        }

        /// <summary>
        /// GetSpatialHierarchy
        /// </summary>
        public static HierarchyNode GetSpatialHierarchy(IModel model, string terminalEntityLabel = null)
        {
            return GetSpatialHierarchy(model.Instances.FirstOrDefault<IIfcProject>(), terminalEntityLabel, new HashSet<int>());
        }
        private static HierarchyNode GetSpatialHierarchy(IIfcObjectDefinition objectDef, string terminalEntityLabel, HashSet<int> visited)
        {
            if (objectDef == null || !visited.Add(objectDef.EntityLabel))
                return null;
            bool isTargetType = terminalEntityLabel != null &&
                string.Equals(terminalEntityLabel, objectDef.ExpressType.ExpressName, System.StringComparison.OrdinalIgnoreCase);
            var isComposition = !isTargetType;
            var node = new HierarchyNode(GetProductName(objectDef), objectDef.EntityLabel.ToString(), objectDef.GetType().Name, isComposition);

            bool includeSpaces = string.Equals(terminalEntityLabel, "IfcSpace", System.StringComparison.OrdinalIgnoreCase);
            foreach (var item in objectDef.IsDecomposedBy.SelectMany(r => r.RelatedObjects).OfType<IIfcSpatialStructureElement>())
            {
                if (!includeSpaces && item is IIfcSpace)
                    continue;

                // Stop below a target node unless it nests another node of the same target type
                // (e.g. an IFC 4.3 environment IfcSite containing structure-specific IfcSites,
                // or a storey containing a mezzanine storey).
                bool childMatchesTarget = terminalEntityLabel != null &&
                    string.Equals(terminalEntityLabel, item.ExpressType.ExpressName, System.StringComparison.OrdinalIgnoreCase);
                if (!isComposition && !childMatchesTarget)
                    continue;

                var nextLevelNode = GetSpatialHierarchy(item, terminalEntityLabel, visited);
                if (nextLevelNode != null)
                {
                    nextLevelNode.AddParentId(node.Id);
                    node.Children.Add(nextLevelNode);
                }
            }
            return node;
        }

        /// <summary>
        /// Spatial structure only, from the project down, stopping below any element for which
        /// <paramref name="isTerminal"/> holds. Built for the IFC 4.3 structure, where the depth
        /// of the tree varies: sites nest in sites, facility parts in facility parts.
        /// </summary>
        public static HierarchyNode GetSpatialHierarchy(IModel model, System.Func<IIfcObjectDefinition, bool> isTerminal)
        {
            return GetSpatialHierarchy(model.Instances.FirstOrDefault<IIfcProject>(), isTerminal, isRoot: true);
        }
        private static HierarchyNode GetSpatialHierarchy(IIfcObjectDefinition objectDef, System.Func<IIfcObjectDefinition, bool> isTerminal, bool isRoot = false)
        {
            if (objectDef == null)
                return null;
            // The project is the root whatever the predicate says: it is not a spatial element,
            // so a predicate such as "stop at anything non-spatial" would otherwise end the tree
            // before it started.
            bool terminal = !isRoot && isTerminal(objectDef);
            var node = new HierarchyNode(GetProductName(objectDef), objectDef.EntityLabel.ToString(), objectDef.GetType().Name, !terminal);
            if (terminal)
                return node;

            foreach (var item in objectDef.IsDecomposedBy.SelectMany(r => r.RelatedObjects).OfType<IIfcSpatialStructureElement>())
            {
                var child = GetSpatialHierarchy(item, isTerminal);
                child.AddParentId(node.Id);
                node.Children.Add(child);
            }
            return node;
        }

        private static string GetEntityCountText<T>(IEnumerable<T> enumerable)
        {
            string countText = enumerable.Count() > 1 ? $"{enumerable.Count()} entities" : $"{enumerable.Count()} entity";
            return countText;
        }
        private static string GetProductName(IIfcRoot product)
        {
            var name = product.Name;
            if (string.IsNullOrEmpty(name))
            {
                name = product.ExpressType.Name.Replace("Ifc", "");
            }
            return name;
        }
        private static List<IIfcProduct> GetIfcProductsInIfcSpace(IIfcObjectDefinition objectDef)
        {
            List<IIfcProduct> collection = new List<IIfcProduct>();
            foreach (var item in objectDef.IsDecomposedBy.SelectMany(r => r.RelatedObjects))
            {
                if (item is IIfcSpace spaceElement)
                    if (spaceElement != null)
                    {
                        var containedElements = spaceElement.ContainsElements.SelectMany(rel => rel.RelatedElements);
                        collection.AddRange(containedElements);
                    }
            }
            return collection;
        }
    }

}
