using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Xbim.Common;
using Xbim.Common.Metadata;
using Xbim.Ifc4.Interfaces;

namespace IfcToolbox.Core.Entities
{
    public sealed class EntityProxy : IEquatable<EntityProxy>, IEntityProxy
    {
        private readonly int _hashCode;

        //Proxy class for entity props fast compare
        public EntityProxy(IPersistEntity entity)
        {
            LoadFullProps(entity);
            _hashCode = ComputeHashCode();
        }

        public ExpressType ExpressType { get; set; }
        public IList<object> Properties { get; set; }
        public IList<string> PropertyNames { get; set; }
        public IPersistEntity Entity { get; set; }

        /// <summary>
        /// Entities that carry semantic identity or 1-to-1 IFC schema ownership rules and must
        /// never be collapsed into a single shared instance by generic structural deduplication:
        /// - IIfcRoot: every rooted entity owns a distinct GlobalId / lifecycle.
        /// - IIfcProductRepresentation: IfcProductDefinitionShape has EXPRESS WHERE rule OnlyOneProduct (SIZEOF(ShapeOfProduct) = 1).
        /// - IIfcObjectPlacement: keeps 1-to-1 placement ownership per product while sharing inner IfcAxis2Placement3D/points.
        /// - IIfcGeometricRepresentationContext &amp; IFCSIUNIT: project context / unit definitions.
        /// </summary>
        public static bool CanMergeEntity(IPersistEntity entity) =>
            entity != null
            && !(entity is IIfcRoot)
            && !(entity is IIfcProductRepresentation)
            && !(entity is IIfcObjectPlacement)
            && !(entity is IIfcGeometricRepresentationContext)
            && entity.ExpressType?.ExpressNameUpper != "IFCSIUNIT";

        public bool Equals(EntityProxy other)
        {
            if (other == null) return false;
            if (ReferenceEquals(this.Entity, other.Entity))
                return true;
            if (this.ExpressType != other.ExpressType)
                return false;
            if (!CanMergeEntity(this.Entity) || !CanMergeEntity(other.Entity))
                return false;
            if (this._hashCode != other._hashCode)
                return false;
            if (this.PropertyNames.Count != other.PropertyNames.Count || this.Properties.Count != other.Properties.Count)
                return false;
            for (int i = 0; i < this.PropertyNames.Count; i++)
                if (this.PropertyNames[i] != other.PropertyNames[i])
                    return false;
            for (int i = 0; i < this.Properties.Count; i++)
            {
                if (this.Properties[i] == null && other.Properties[i] == null)
                    continue;
                if (this.Properties[i] == null || other.Properties[i] == null)
                    return false;
                if (!this.Properties[i].Equals(other.Properties[i]))
                    return false;
            }
            return true;
        }
        public override bool Equals(object obj)
        {
            return (obj is EntityProxy proxy) && this.Equals(proxy);
        }
        public override int GetHashCode() => _hashCode;

        private int ComputeHashCode()
        {
            var hc = new HashCode();
            hc.Add(ExpressType);
            for (int i = 0; i < Properties.Count; i++)
            {
                hc.Add(PropertyNames[i], StringComparer.Ordinal);
                hc.Add(Properties[i]);
            }
            return hc.ToHashCode();
        }

        private void LoadFullProps(IPersistEntity entity)
        {
            Entity = entity;
            ExpressType = entity.ExpressType;
            Properties = new List<object>();
            PropertyNames = new List<string>();

            var pInfos = ExpressType.Properties.Values
                .Where(p => p.EntityAttribute != null && p.EntityAttribute.Order > 0)
                .OrderBy(p => p.EntityAttribute.Order)
                .Select(p => p.PropertyInfo);
            foreach (var pInfo in pInfos)
            {
                var pVal = pInfo.GetValue(entity);
                if (pVal == null)
                    continue;

                if (pVal is IOptionalItemSet optSet && !optSet.Initialized)
                    continue;

                if (pVal is IList itemSet)
                {
                    Properties.Add(itemSet.Count);
                    PropertyNames.Add(pInfo.Name + "#len");
                    for (int i = 0; i < itemSet.Count; i++)
                    {
                        var item = itemSet[i];
                        if (item is IList nestedItemSet)
                        {
                            Properties.Add(nestedItemSet.Count);
                            PropertyNames.Add(pInfo.Name + "#rowlen");
                            for (int j = 0; j < nestedItemSet.Count; j++)
                            {
                                Properties.Add(nestedItemSet[j]);
                                PropertyNames.Add(pInfo.Name);
                            }
                            continue;
                        }
                        Properties.Add(item);
                        PropertyNames.Add(pInfo.Name);
                    }
                    continue;
                }
                Properties.Add(pVal);
                PropertyNames.Add(pInfo.Name);
            }
        }
    }
}
