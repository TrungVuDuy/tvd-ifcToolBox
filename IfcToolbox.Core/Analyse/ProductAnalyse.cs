using System.Collections.Generic;
using System.Linq;
using Xbim.Common;
using Xbim.Ifc4.Interfaces;

namespace IfcToolbox.Core.Analyse
{
    public class ProductAnalyse
    {
        /// <summary>
        /// Pop all building element in spatial elements for InsertCopy.
        /// If only bring spatial element, the hierarchy will missing and IfcProject will not copied over.
        /// </summary>
        /// <param name="model"></param>
        /// <param name="entities"></param>
        /// <returns></returns>
        public static HashSet<IIfcProduct> PrepareRequiredProducts(IModel model, IEnumerable<IPersistEntity> entities)
        {
            return PrepareRequiredProducts(model, entities.Select(e => e.EntityLabel));
        }
        public static HashSet<IIfcProduct> PrepareRequiredProducts(IModel model, IPersistEntity entity)
        {
            return PrepareRequiredProducts(model, new List<int> { entity.EntityLabel });
        }
        public static HashSet<IIfcProduct> PrepareRequiredProducts(IModel model, IEnumerable<string> entities)
        {
            var intList = entities.Select(s => new { Success = int.TryParse(s, out var value), value })
                 .Where(pair => pair.Success).Select(pair => pair.value);
            return PrepareRequiredProducts(model, intList);
        }
        public static HashSet<IIfcProduct> PrepareRequiredProducts(IModel model, IEnumerable<int> entityLables)
        {
            var requiredProducts = new HashSet<IIfcProduct>();
            if (entityLables == null)
                return requiredProducts;
            var labelSet = new HashSet<int>(entityLables);
            var products = model.Instances.OfType<IIfcProduct>().Where(x => labelSet.Contains(x.EntityLabel)).ToList();
            if (products.Count == 0)
                return requiredProducts;

            var visited = new HashSet<int>();
            foreach (var entity in products)
            {
                if (entity is IIfcSpatialElement)
                {
                    GetIfcProductInHierarchy(entity, requiredProducts, visited);
                }
                else
                {
                    CollectProductAndParts(entity, requiredProducts, visited);
                }
            }
            return requiredProducts;
        }

        #region Private methodes
        private static HashSet<IIfcProduct> GetIfcProductInHierarchy(IIfcObjectDefinition o, HashSet<IIfcProduct> relatedEntities = null, HashSet<int> visited = null)
        {
            relatedEntities ??= new HashSet<IIfcProduct>();
            visited ??= new HashSet<int>();
            if (o == null || !visited.Add(o.EntityLabel))
                return relatedEntities;

            if (o is IIfcSpatialElement spatialElement)
            {
                // Contained elements plus any decomposed sub-parts (e.g. Tekla IfcElementAssembly -> IfcBeam/IfcPlate/bolts/rebars).
                var containedElements = spatialElement.ContainsElements.SelectMany(rel => rel.RelatedElements);
                foreach (var element in containedElements)
                    CollectProductAndParts(element, relatedEntities, visited);
            }

            // Spatial decomposition (sub-sites, storeys, facility parts) AND physical elements aggregated directly
            // under a spatial container (common in IFC 4.3 bridge/road parts and roof/building assemblies).
            foreach (var item in o.IsDecomposedBy.SelectMany(r => r.RelatedObjects))
            {
                if (item is IIfcSpatialElement)
                    GetIfcProductInHierarchy(item, relatedEntities, visited);
                else if (item is IIfcProduct nonSpatialProduct)
                    CollectProductAndParts(nonSpatialProduct, relatedEntities, visited);
            }

            return relatedEntities;
        }

        private static void CollectProductAndParts(IIfcProduct product, HashSet<IIfcProduct> relatedEntities, HashSet<int> visited)
        {
            if (product == null)
                return;
            relatedEntities.Add(product);
            if (!visited.Add(product.EntityLabel))
                return;

            foreach (var child in product.IsDecomposedBy.SelectMany(r => r.RelatedObjects))
            {
                if (child is IIfcProduct childProduct && !(childProduct is IIfcSpatialElement))
                    CollectProductAndParts(childProduct, relatedEntities, visited);
            }
        }

        private static HashSet<IIfcObjectDefinition> GetDecomposesObject(IIfcObjectDefinition o, HashSet<IIfcObjectDefinition> relatedEntities = null)
        {
            if (relatedEntities == null)
                relatedEntities = new HashSet<IIfcObjectDefinition>();

            if (o != null && o.Decomposes != null)
                foreach (var item in o.Decomposes.Select(r => r.RelatingObject))
                {
                    relatedEntities.Add(item);
                    GetDecomposesObject(item, relatedEntities);
                }
            return relatedEntities;
        }
        #endregion
    }
}
