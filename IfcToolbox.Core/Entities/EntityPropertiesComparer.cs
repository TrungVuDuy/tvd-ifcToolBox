using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Xbim.Common;

namespace IfcToolbox.Core.Entities
{
    public sealed class EntityPropertiesComparer : IEqualityComparer<IPersistEntity>
    {
        public bool Equals(IPersistEntity self, IPersistEntity other)
        {
            if (ReferenceEquals(self, other))
                return true;
            if (self == null || other == null || self.ExpressType != other.ExpressType)
                return false;

            var metaProperties = self.ExpressType.Properties.Values.Where(p =>
                        p.EntityAttribute != null && p.EntityAttribute.Order > 0);

            foreach (var pInfo in metaProperties.Select(p => p.PropertyInfo))
            {
                var pValSelf = pInfo.GetValue(self);
                var pValOther = pInfo.GetValue(other);
                if (!ValuesEqual(pValSelf, pValOther))
                    return false;
            }
            return true;
        }

        private static bool ValuesEqual(object a, object b)
        {
            bool aUninit = a == null || (a is IOptionalItemSet optA && !optA.Initialized);
            bool bUninit = b == null || (b is IOptionalItemSet optB && !optB.Initialized);
            if (aUninit && bUninit)
                return true;
            if (aUninit || bUninit)
                return false;

            if (a is IList listA && b is IList listB)
            {
                if (listA.Count != listB.Count)
                    return false;
                for (int i = 0; i < listA.Count; i++)
                    if (!ValuesEqual(listA[i], listB[i]))
                        return false;
                return true;
            }

            return object.Equals(a, b);
        }

        public int GetHashCode(IPersistEntity obj)
        {
            return obj.ExpressType == null ? 0 : obj.ExpressType.GetHashCode();
        }
    }
}
