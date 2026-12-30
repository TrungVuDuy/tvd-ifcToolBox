using Serilog;
using System.Collections.Generic;
using System.Linq;
using Xbim.Common;
using Xbim.Ifc4.Interfaces;

namespace IfcToolbox.Core.Editors
{
    public class PointOptimization
    {
        #region OptimizePoints
        /// <summary>
        /// Merges coincident IfcCartesianPoints and, when <paramref name="withPrecision"/> is set,
        /// rewrites them at the requested number of decimals.
        /// Works for every schema: in Xbim 6 IFC2x3 entities implement the Xbim.Ifc4 interfaces too,
        /// which is why the former per-schema overloads (and PointProxy) are gone.
        /// </summary>
        public static Dictionary<IPersistEntity, IPersistEntity> OptimizePoints(IModel model, IEnumerable<IIfcCartesianPoint> points, bool withPrecision = true, int precision = 4)
        {
            static double NormalizeZero(double v) => v == 0d ? 0d : v;
            (int Dim, double X, double Y, double Z) TargetKey(IIfcCartesianPoint p)
            {
                int dim = p.Coordinates.Count;
                double x = dim >= 1 ? p.X : 0d;
                double y = dim >= 2 ? p.Y : 0d;
                double z = dim >= 3 ? p.Z : 0d;
                if (withPrecision)
                {
                    x = System.Math.Round(x, precision);
                    y = System.Math.Round(y, precision);
                    z = System.Math.Round(z, precision);
                }
                return (dim, NormalizeZero(x), NormalizeZero(y), NormalizeZero(z));
            }

            var pointList = points.ToList();
            var createdPoints = new List<IIfcCartesianPoint>();
            var entityMap = new Dictionary<IPersistEntity, IPersistEntity>();

            foreach (var group in pointList.GroupBy(TargetKey))
            {
                var members = group.ToList();
                // Prefer an existing point that already has the exact rounded coordinates.
                var keeper = !withPrecision
                    ? members[0]
                    : members.FirstOrDefault(p => !PointPrecision.NeedOptimize(p, precision));

                if (keeper == null)
                {
                    keeper = PointFactory.CreatePoint(model, members[0], true, precision);
                    if (keeper != null)
                        createdPoints.Add(keeper);
                }

                if (keeper == null)
                    continue;

                foreach (var member in members)
                {
                    if (member.EntityLabel != keeper.EntityLabel)
                        entityMap.Add(member, keeper);
                }
            }

            if (entityMap.Count > 0)
            {
                var updatedEntities = new List<IPersistEntity>(pointList.Count + createdPoints.Count);
                updatedEntities.AddRange(pointList);
                updatedEntities.AddRange(createdPoints);
                var replacer = new EntityReplacer();
                replacer.ReplaceEntities(model, updatedEntities, entityMap);
            }
            return entityMap;
        }
        #endregion

        #region OptimizePointLists
        public static Dictionary<IPersistEntity, IPersistEntity> OptimizePointLists(IModel model, bool withPrecision = true, int precision = 4)
        {
            var entityMap = new Dictionary<IPersistEntity, IPersistEntity>();
            if (!withPrecision)
                return entityMap;

            List<Xbim.Ifc4.Interfaces.IIfcCartesianPointList> pointLists = model.Instances.OfType<Xbim.Ifc4.Interfaces.IIfcCartesianPointList>().ToList();

            var createdPointLists = new List<Xbim.Ifc4.Interfaces.IIfcCartesianPointList>();
            foreach (var pointList in pointLists)
            {
                List<List<double>> valueTable = GetPointListValue(pointList, precision);
                if (pointList is Xbim.Ifc4.Interfaces.IIfcCartesianPointList3D pl3d)
                {
                    var createdPointList = CreatePointList3D(model, valueTable, pl3d);
                    createdPointLists.Add(createdPointList);
                    entityMap.Add(pointList, createdPointList);
                }
                else if (pointList is Xbim.Ifc4.Interfaces.IIfcCartesianPointList2D pl2d)
                {
                    var createdPointList = CreatePointList2D(model, valueTable, pl2d);
                    createdPointLists.Add(createdPointList);
                    entityMap.Add(pointList, createdPointList);
                }
            }

            pointLists.AddRange(createdPointLists);
            var replacer = new EntityReplacer();
            replacer.ReplaceEntities(model, pointLists, entityMap);
            return entityMap;
        }

        // Created through the model's own schema: IfcCartesianPointList is IFC4 onwards, and
        // IFC4X3 needs its own class, not the IFC4 one.
        private static IIfcCartesianPointList3D CreatePointList3D(IModel model, List<List<double>> table, IIfcCartesianPointList3D source = null)
        {
            var pointList = SchemaEntityFactory.New<IIfcCartesianPointList3D>(model, "IfcCartesianPointList3D");
            for (int i = 0; i < table.Count; i++)
                pointList.CoordList.GetAt(i).AddRange(table[i].Select(v => new Xbim.Ifc4.MeasureResource.IfcLengthMeasure(v)));
            CopyTags(source, pointList);
            return pointList;
        }
        private static IIfcCartesianPointList2D CreatePointList2D(IModel model, List<List<double>> table, IIfcCartesianPointList2D source = null)
        {
            var pointList = SchemaEntityFactory.New<IIfcCartesianPointList2D>(model, "IfcCartesianPointList2D");
            for (int i = 0; i < table.Count; i++)
                pointList.CoordList.GetAt(i).AddRange(table[i].Select(v => new Xbim.Ifc4.MeasureResource.IfcLengthMeasure(v)));
            CopyTags(source, pointList);
            return pointList;
        }

        private static void CopyTags(IPersistEntity source, IPersistEntity target)
        {
            if (source == null || target == null)
                return;
            var tagProp = source.ExpressType.Properties.Values.FirstOrDefault(p => p.PropertyInfo.Name == "TagList")?.PropertyInfo;
            if (tagProp == null)
                return;
            if (tagProp.GetValue(source) is IOptionalItemSet srcOpt && !srcOpt.Initialized)
                return;
            if (tagProp.GetValue(source) is System.Collections.IList srcTags && srcTags.Count > 0 &&
                tagProp.GetValue(target) is System.Collections.IList dstTags)
            {
                foreach (var tag in srcTags)
                    dstTags.Add(tag);
            }
        }

        private static List<List<double>> GetPointListValue(Xbim.Ifc4.Interfaces.IIfcCartesianPointList entite, int precision)
        {
            List<List<double>> table = new List<List<double>>();
            if (entite is Xbim.Ifc4.Interfaces.IIfcCartesianPointList3D pointList3d)
            {
                foreach (var coordList in pointList3d.CoordList)
                {
                    // Cast rather than parse the string form, which depends on the machine's culture.
                    var values = coordList.Select(x => (double)x.Value).ToList();
                    table.Add(PointPrecision.Optimize(precision, values));
                }
            }
            else if (entite is Xbim.Ifc4.Interfaces.IIfcCartesianPointList2D pointList2d)
            {
                foreach (var coordList in pointList2d.CoordList)
                {
                    var values = coordList.Select(x => (double)x.Value).ToList();
                    table.Add(PointPrecision.Optimize(precision, values));
                }
            }
            return table;
        }

        public static void LogMergeMap(Dictionary<IPersistEntity, IPersistEntity> mergeMap)
        {
            Log.Information($"MergeMap Count: {mergeMap.Count()}");
            foreach (var item in mergeMap)
                Log.Information($"Mapping: {item.Key} --> {item.Value}");
        }
        #endregion
    }
}
