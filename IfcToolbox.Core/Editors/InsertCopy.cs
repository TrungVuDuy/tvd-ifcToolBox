using System;
using System.Collections.Generic;
using Xbim.Common;
using Xbim.Ifc;
using IfcToolbox.Core.Utilities;
using Xbim.IO;

namespace IfcToolbox.Core.Editors
{
    public class InsertCopy
    {
        /// <summary>
        /// Storage backend for the temporary model that receives the copy.
        /// Esent is deliberately not used: under Xbim 6 its InsertCopy path throws
        /// InvalidCastException (List&lt;IPersist&gt; -> IExpressEnumerable) as soon as products
        /// are copied with geometry, which broke every split strategy except DataOnly.
        /// Trade-off: a memory backed model needs more RAM on very large files.
        /// </summary>
        private const XbimStoreType CopyStoreType = XbimStoreType.InMemoryModel;

        /// <summary>
        /// SaveAs contain Transaction, need to out of other Transactions.
        /// </summary>
        public static void SaveAs(IfcStore model, string filePath, bool deleteOld = true, bool keepLabel = false)
        {
            using (var iModel = IfcStore.Create(ToolboxFiles.Credentials(), ((IModel)model).SchemaVersion, CopyStoreType))
            {
                using (var cache = model.BeginInverseCaching())
                using (var txn = iModel.BeginTransaction("InsertCopy with caching"))
                {
                    var map = new XbimInstanceHandleMap(model, iModel);
                    if (deleteOld)
                    {
                        // The Xbim 6 interface layer is schema independent, so no branch per schema.
                        iModel.InsertCopy(model.Instances.OfType<Xbim.Ifc4.Interfaces.IIfcProduct>(),
                                true, keepLabel, map);
                    }
                    else
                    {
                        foreach (var instance in model.Instances)
                            iModel.InsertCopy(instance, map, SemanticFilter.GetAll(), true, keepLabel);
                    }
                    txn.Commit();
                }
                UpdateHeader(model, iModel);
                ToolboxFiles.Save(iModel, filePath);
            }
        }

        public static void CopyProducts(IfcStore model, string filePath, IEnumerable<Xbim.Ifc4.Interfaces.IIfcProduct> products, bool keepLabel = false)
        {
            using (var iModel = IfcStore.Create(ToolboxFiles.Credentials(), ((IModel)model).SchemaVersion, CopyStoreType))
            {
                using (model.BeginEntityCaching())
                using (model.BeginInverseCaching())
                using (var txn = iModel.BeginTransaction("InsertCopy with IfcProducts"))
                {
                    var map = new XbimInstanceHandleMap(model, iModel);
                    iModel.InsertCopy(products, true, keepLabel, map);
                    txn.Commit();
                }
                UpdateHeader(model, iModel);
                ToolboxFiles.Save(iModel, filePath);
            }
        }

        public static void CopyOnlyProperties(IfcStore model, string filePath, bool keepLabel = false)
        {
            using (var iModel = IfcStore.Create(ToolboxFiles.Credentials(), ((IModel)model).SchemaVersion, CopyStoreType))
            {
                using (model.BeginEntityCaching())
                using (model.BeginInverseCaching())
                using (var txn = iModel.BeginTransaction("InsertCopy without geometry"))
                {
                    var map = new XbimInstanceHandleMap(model, iModel);
                    iModel.InsertCopy(model.Instances.OfType<Xbim.Ifc4.Interfaces.IIfcProduct>(), false, keepLabel, map);
                    txn.Commit();
                }
                UpdateHeader(model, iModel);
                ToolboxFiles.Save(iModel, filePath);
            }
        }

        private static void UpdateHeader(IfcStore source, IfcStore target)
        {
            if (source?.Header == null || target?.Header == null)
                return;

            if (source.Header.FileDescription != null && target.Header.FileDescription != null)
            {
                target.Header.FileDescription.ImplementationLevel = source.Header.FileDescription.ImplementationLevel;
                target.Header.FileDescription.Description.Clear();
                foreach (var desc in source.Header.FileDescription.Description)
                    target.Header.FileDescription.Description.Add(desc);
            }

            if (source.Header.FileSchema != null && target.Header.FileSchema != null)
            {
                target.Header.FileSchema.Schemas.Clear();
                foreach (var schema in source.Header.FileSchema.Schemas)
                    target.Header.FileSchema.Schemas.Add(schema);
            }

            if (source.Header.FileName != null && target.Header.FileName != null)
            {
                target.Header.FileName.Name = source.Header.FileName.Name;
                target.Header.FileName.TimeStamp = source.Header.FileName.TimeStamp;
                target.Header.FileName.PreprocessorVersion = source.Header.FileName.PreprocessorVersion;
                target.Header.FileName.OriginatingSystem = source.Header.FileName.OriginatingSystem;
                target.Header.FileName.AuthorizationName = source.Header.FileName.AuthorizationName;

                target.Header.FileName.AuthorName.Clear();
                if (source.Header.FileName.AuthorName != null)
                    foreach (var author in source.Header.FileName.AuthorName)
                        target.Header.FileName.AuthorName.Add(author);

                target.Header.FileName.Organization.Clear();
                if (source.Header.FileName.Organization != null)
                    foreach (var org in source.Header.FileName.Organization)
                        target.Header.FileName.Organization.Add(org);

                target.Header.FileName.AuthorizationMailingAddress.Clear();
                if (source.Header.FileName.AuthorizationMailingAddress != null)
                    foreach (var addr in source.Header.FileName.AuthorizationMailingAddress)
                        target.Header.FileName.AuthorizationMailingAddress.Add(addr);
            }
        }
    }
}

