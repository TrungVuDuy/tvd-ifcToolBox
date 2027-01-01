using IfcToolbox.Cli;
using IfcToolbox.Core.Analyse;
using IfcToolbox.Core.Convert;
using IfcToolbox.Core.Editors;
using IfcToolbox.Core.Extensions;
using IfcToolbox.Core.Geo;
using IfcToolbox.Core.Hierarchy;
using IfcToolbox.Core.Ids.Model;
using IfcToolbox.Core.Ids.Validation;
using IfcToolbox.Core.Utilities;
using IfcToolbox.Tools.Configurations;
using IfcToolbox.Tools.Processors;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Xbim.Common;
using Xbim.Common.Step21;
using Xbim.Ifc;
using Xbim.Ifc4.Interfaces;
using Xbim.Ifc4.MeasureResource;
using Xbim.Ifc4.UtilityResource;
using Xbim.IO;
using Xbim.IO.Step21;
using Xunit;

namespace IfcToolbox.Tests
{
    /// <summary>
    /// Regression tests for real-world BIM/IFC edge cases (Tekla assemblies, IFC 4.3 bridge/road
    /// aggregations, missing optional STEP attributes, mass units in IDS, multi-context models,
    /// IfcConvert pipe saturation, IFC-to-IFC conversion safety, and schema WHERE rules).
    /// </summary>
    public class ProductionStabilityTests
    {
        private static string NewPath(string name)
        {
            var folder = Path.Combine(LocalFiles.TestOutputFolder, "ProductionStability");
            Directory.CreateDirectory(folder);
            return Path.Combine(folder, name);
        }

        private static IfcGloballyUniqueId NewGuidId() =>
            new IfcGloballyUniqueId(StepGuidHelper.ConvertToBase64(Guid.NewGuid()));

        [Fact]
        public void SplitByObjectType_WhenProductsHaveNullObjectType_DoesNotThrow()
        {
            var source = NewPath("NullObjectType.ifc");
            File.Copy(LocalFiles.Ifc4_SampleHouse, source, overwrite: true);
            using (var setup = ToolboxFiles.Open(source))
            {
                using (var txn = setup.BeginTransaction("Clear one ObjectType"))
                {
                    // Real-world Tekla/Revit/Civil3D files routinely leave ObjectType unset ($).
                    var wall = setup.Instances.OfType<IIfcWall>().First();
                    wall.ObjectType = null;
                    txn.Commit();
                }
                ToolboxFiles.Save(setup, source);
            }

            var config = ConfigFactory.CreateConfigSplit();
            config.SplitStrategy = SplitStrategy.ByObjectType;
            config.SelectedItems = new List<string> { "Chair - Dining" };
            config.Suffix = "ChairsOnly";

            var result = SplitterProcessor.Process(source, config);
            Assert.True(result.Success);
            var output = Assert.Single(result.FilePaths);
            using var splitModel = IfcStore.Open(output);
            var products = splitModel.Instances.OfType<IIfcProduct>()
                .Where(p => p is not IIfcSpatialStructureElement)
                .ToList();
            Assert.NotEmpty(products);
            Assert.All(products, p => Assert.Equal("Chair - Dining", p.ObjectType?.ToString()));
        }

        [Fact]
        public void SplitBySpatialContainer_WhenNamesAreNull_UsesPlaceholderWithoutCrashing()
        {
            var source = NewPath("UnnamedSpatial.ifc");
            File.Copy(LocalFiles.Ifc4_SampleHouse, source, overwrite: true);
            int buildingLabel;
            int storeyLabel;
            using (var setup = ToolboxFiles.Open(source))
            {
                using (var txn = setup.BeginTransaction("Clear spatial names"))
                {
                    var building = setup.Instances.OfType<IIfcBuilding>().First();
                    building.Name = null;
                    buildingLabel = building.EntityLabel;

                    var storey = setup.Instances.OfType<IIfcBuildingStorey>().First();
                    storey.Name = null;
                    storeyLabel = storey.EntityLabel;
                    txn.Commit();
                }
                ToolboxFiles.Save(setup, source);
            }

            var byBuilding = ConfigFactory.CreateConfigSplit();
            byBuilding.SplitStrategy = SplitStrategy.ByBuilding;
            byBuilding.SelectedItems = new List<string> { buildingLabel.ToString() };
            var buildingOut = Assert.Single(SplitterProcessor.Process(source, byBuilding).FilePaths);
            Assert.True(File.Exists(buildingOut));

            var byStorey = ConfigFactory.CreateConfigSplit();
            byStorey.SplitStrategy = SplitStrategy.ByBuildingStorey;
            byStorey.SelectedItems = new List<string> { storeyLabel.ToString() };
            var storeyOut = Assert.Single(SplitterProcessor.Process(source, byStorey).FilePaths);
            Assert.True(File.Exists(storeyOut));
        }

        [Fact]
        public void SplitTeklaStyleElementAssembly_IncludesAllDecomposedParts()
        {
            var source = NewPath("TeklaAssembly.ifc");
            string assemblyGuid;
            string beamGuid;
            string plateGuid;
            int assemblyLabel;
            int storeyLabel;

            using (var model = IfcStore.Create(ToolboxFiles.Credentials(), XbimSchemaVersion.Ifc4, XbimStoreType.InMemoryModel))
            {
                using (var txn = model.BeginTransaction("Build Tekla-style assembly"))
                {
                    var project = SchemaEntityFactory.New<IIfcProject>(model, "IfcProject");
                    project.GlobalId = NewGuidId();
                    project.Name = "Steel Bridge";

                    var storey = SchemaEntityFactory.New<IIfcBuildingStorey>(model, "IfcBuildingStorey");
                    storey.GlobalId = NewGuidId();
                    storey.Name = "Deck Level";
                    storeyLabel = storey.EntityLabel;

                    var projRel = SchemaEntityFactory.New<IIfcRelAggregates>(model, "IfcRelAggregates");
                    projRel.GlobalId = NewGuidId();
                    projRel.RelatingObject = project;
                    projRel.RelatedObjects.Add(storey);

                    // In Tekla Structures, the assembly is contained in the storey while its
                    // beams/plates are decomposed under the assembly via IfcRelAggregates (not
                    // directly in IfcRelContainedInSpatialStructure).
                    var assembly = SchemaEntityFactory.New<IIfcElementAssembly>(model, "IfcElementAssembly");
                    assembly.GlobalId = NewGuidId();
                    assembly.Name = "B-101";
                    assemblyGuid = assembly.GlobalId.ToString();
                    assemblyLabel = assembly.EntityLabel;

                    var beam = SchemaEntityFactory.New<IIfcBeam>(model, "IfcBeam");
                    beam.GlobalId = NewGuidId();
                    beam.Name = "MAIN_GIRDER";
                    beamGuid = beam.GlobalId.ToString();

                    var plate = SchemaEntityFactory.New<IIfcPlate>(model, "IfcPlate");
                    plate.GlobalId = NewGuidId();
                    plate.Name = "STIFFENER_PL12";
                    plateGuid = plate.GlobalId.ToString();

                    var containRel = SchemaEntityFactory.New<IIfcRelContainedInSpatialStructure>(model, "IfcRelContainedInSpatialStructure");
                    containRel.GlobalId = NewGuidId();
                    containRel.RelatingStructure = storey;
                    containRel.RelatedElements.Add(assembly);

                    var aggRel = SchemaEntityFactory.New<IIfcRelAggregates>(model, "IfcRelAggregates");
                    aggRel.GlobalId = NewGuidId();
                    aggRel.RelatingObject = assembly;
                    aggRel.RelatedObjects.Add(beam);
                    aggRel.RelatedObjects.Add(plate);

                    txn.Commit();
                }
                ToolboxFiles.Save(model, source);
            }

            // 1. Splitting by picking the assembly directly (ByProduct) must bring its parts.
            var byProduct = ConfigFactory.CreateConfigSplit();
            byProduct.SplitStrategy = SplitStrategy.ByProduct;
            byProduct.SelectedItems = new List<string> { assemblyLabel.ToString() };
            byProduct.Suffix = "PickedAssembly";
            var pickedOut = Assert.Single(SplitterProcessor.Process(source, byProduct).FilePaths);
            using (var result = IfcStore.Open(pickedOut))
            {
                var guids = result.Instances.OfType<IIfcElement>().Select(e => e.GlobalId.ToString()).ToHashSet();
                Assert.Contains(assemblyGuid, guids);
                Assert.Contains(beamGuid, guids);
                Assert.Contains(plateGuid, guids);
            }

            // 2. Splitting by storey must also include all decomposed parts of the assembly.
            var byStorey = ConfigFactory.CreateConfigSplit();
            byStorey.SplitStrategy = SplitStrategy.ByBuildingStorey;
            byStorey.SelectedItems = new List<string> { storeyLabel.ToString() };
            // Add an IfcBuilding wrapper check: even without an IfcBuilding parent, selected storeys must not be silently dropped!
            var storeyOut = Assert.Single(SplitterProcessor.Process(source, byStorey).FilePaths);
            using (var result = IfcStore.Open(storeyOut))
            {
                var guids = result.Instances.OfType<IIfcElement>().Select(e => e.GlobalId.ToString()).ToHashSet();
                Assert.Contains(assemblyGuid, guids);
                Assert.Contains(beamGuid, guids);
                Assert.Contains(plateGuid, guids);
            }
        }

        [Fact]
        public void SplitIfc4x3FacilityPart_WithAggregatedElementsOnly_WritesSubModel()
        {
            var source = NewPath("BridgeAggregatedPart.ifc");
            string slabGuid;
            int partLabel;

            using (var model = IfcStore.Create(ToolboxFiles.Credentials(), XbimSchemaVersion.Ifc4x3, XbimStoreType.InMemoryModel))
            {
                using (var txn = model.BeginTransaction("Build IFC 4.3 bridge part with aggregated slab"))
                {
                    var project = SchemaEntityFactory.New<IIfcProject>(model, "IfcProject");
                    project.GlobalId = NewGuidId();

                    var bridge = SchemaEntityFactory.New<IIfcSpatialStructureElement>(model, "IfcBridge");
                    bridge.GlobalId = NewGuidId();
                    bridge.Name = "Main Bridge";

                    var bridgePart = SchemaEntityFactory.New<IIfcSpatialStructureElement>(model, "IfcBridgePart");
                    bridgePart.GlobalId = NewGuidId();
                    bridgePart.Name = "Deck Superstructure";
                    partLabel = bridgePart.EntityLabel;

                    var deckSlab = SchemaEntityFactory.New<IIfcSlab>(model, "IfcSlab");
                    deckSlab.GlobalId = NewGuidId();
                    deckSlab.Name = "Deck Slab Span 1";
                    slabGuid = deckSlab.GlobalId.ToString();

                    var r1 = SchemaEntityFactory.New<IIfcRelAggregates>(model, "IfcRelAggregates");
                    r1.GlobalId = NewGuidId();
                    r1.RelatingObject = project;
                    r1.RelatedObjects.Add(bridge);

                    var r2 = SchemaEntityFactory.New<IIfcRelAggregates>(model, "IfcRelAggregates");
                    r2.GlobalId = NewGuidId();
                    r2.RelatingObject = bridge;
                    r2.RelatedObjects.Add(bridgePart);

                    // Valid IFC 4.3 pattern: physical element aggregated under facility part via IfcRelAggregates.
                    var r3 = SchemaEntityFactory.New<IIfcRelAggregates>(model, "IfcRelAggregates");
                    r3.GlobalId = NewGuidId();
                    r3.RelatingObject = bridgePart;
                    r3.RelatedObjects.Add(deckSlab);

                    txn.Commit();
                }
                ToolboxFiles.Save(model, source);
            }

            var config = ConfigFactory.CreateConfigSplit();
            config.SplitStrategy = SplitStrategy.ByFacilityPart;
            config.SelectedItems = new List<string> { partLabel.ToString() };

            var output = Assert.Single(SplitterProcessor.Process(source, config).FilePaths);
            using var split = IfcStore.Open(output);
            Assert.Contains(split.Instances.OfType<IIfcSlab>(), s => s.GlobalId.ToString() == slabGuid);
        }

        [Fact]
        public void SpatialHierarchyForSite_ExposesNestedSubSitesForUiPicker()
        {
            using var model = IfcStore.Open(LocalFiles.Ifc4x3_Building);
            var trees = TreesReader.GetSpatialTrees(model);

            static IEnumerable<HierarchyNode> Flatten(HierarchyNode n)
            {
                if (n == null) yield break;
                yield return n;
                foreach (var c in n.Children)
                    foreach (var d in Flatten(c))
                        yield return d;
            }

            var siteNodes = trees.SiteNodes.SelectMany(Flatten).ToList();
            var nestedSite = siteNodes.FirstOrDefault(n => n.Name == "house - site");
            Assert.NotNull(nestedSite);
            Assert.False(nestedSite.IsComposition);
        }

        [Fact]
        public void Relocator_WithMultipleModelContextsAndNullProjectPlacements_DoesNotThrow()
        {
            var source = NewPath("MultiContext.ifc");
            File.Copy(LocalFiles.Ifc4_SampleHouse, source, overwrite: true);
            using (var setup = ToolboxFiles.Open(source))
            {
                using (var txn = setup.BeginTransaction("Add second Model context"))
                {
                    var project = setup.Instances.OfType<IIfcProject>().First();
                    var second = SchemaEntityFactory.New<IIfcGeometricRepresentationContext>(setup, "IfcGeometricRepresentationContext");
                    second.ContextType = "Model";
                    second.CoordinateSpaceDimension = 3;
                    var origin = PointFactory.CreatePoint(setup, new List<double> { 0, 0, 0 });
                    var wcs = SchemaEntityFactory.New<IIfcAxis2Placement3D>(setup, "IfcAxis2Placement3D");
                    wcs.Location = origin;
                    second.WorldCoordinateSystem = wcs;
                    project.RepresentationContexts.Add(second);
                    txn.Commit();
                }
                ToolboxFiles.Save(setup, source);
            }

            var config = ConfigFactory.CreateConfigRelocate();
            config.AlignWorldCoordinates = true;
            config.AlignProjectCoordinates = true;
            config.ProjectPlacements = null; // Must not crash with ArgumentNullException
            config.WorldPlacement = GeoFactory.CreateGeoPlacement(
                new List<double> { 50, 60, 70 }, new List<double> { 1, 0, 0 }, new List<double> { 0, 0, 1 });

            var output = Assert.Single(RelocatorProcessor.Process(source, config).FilePaths);
            using var result = IfcStore.Open(output);
            var modelContexts = result.Instances.OfType<IIfcGeometricRepresentationContext>()
                .Where(c => c is not IIfcGeometricRepresentationSubContext && c.ContextType == "Model")
                .ToList();
            Assert.Equal(2, modelContexts.Count);
            Assert.All(modelContexts, ctx =>
            {
                var loc = ((IIfcAxis2Placement3D)ctx.WorldCoordinateSystem).Location;
                Assert.Equal(new[] { 50d, 60d, 70d }, new[] { loc.X, loc.Y, loc.Z });
            });
        }

        [Fact]
        public void Converter_ToIfcFormat_DoesNotOverwriteSourceFile()
        {
            var source = NewPath("KeepOriginal.ifc");
            File.Copy(LocalFiles.Ifc4_SampleHouse, source, overwrite: true);
            var originalBytes = File.ReadAllBytes(source);

            var config = ConfigFactory.CreateConfigConvert(new ConvertOptionsWrap { UseWorldCoords = true }, ConvertTargetFormat.IFC);
            var result = ConverterProcessor.Process(source, config);

            Assert.True(result.Success);
            var convertedIfc = Assert.Single(result.FilePaths, p => p.EndsWith(".ifc", StringComparison.OrdinalIgnoreCase));
            Assert.NotEqual(Path.GetFullPath(source), Path.GetFullPath(convertedIfc), StringComparer.OrdinalIgnoreCase);
            Assert.Equal(originalBytes, File.ReadAllBytes(source));
            Assert.True(new FileInfo(convertedIfc).Length > 0);

            // Same guarantee for CLI without -o.
            var cliSource = NewPath("KeepOriginalCli.ifc");
            File.Copy(LocalFiles.Ifc4_SampleHouse, cliSource, overwrite: true);
            var outWriter = new StringWriter();
            var errWriter = new StringWriter();
            int exit = CliApp.Run(new[] { "convert", cliSource, "--format", "ifc" }, outWriter, errWriter);
            Assert.True(exit == ExitCodes.Success, errWriter.ToString());
            Assert.Equal(originalBytes, File.ReadAllBytes(cliSource));
        }

        [Fact]
        public async Task ProcessUtility_WhenChildFillsStderrAndStdoutPipes_DoesNotDeadlock()
        {
            // Write >128 KB to stderr BEFORE finishing stdout: exceeds Windows' 4 KB pipe buffer,
            // which deadlocks any parent that reads stdout to EOF synchronously before draining stderr.
            var scriptPath = NewPath("pipe_flood.ps1");
            File.WriteAllText(scriptPath,
                "$line = 'W' * 1024; " +
                "for ($i = 0; $i -lt 160; $i++) { [Console]::Error.WriteLine($line); if ($i % 4 -eq 0) { [Console]::Out.WriteLine($line) } }");

            var cmdWrapper = NewPath("pipe_flood.cmd");
            File.WriteAllText(cmdWrapper, $"@echo off\r\npowershell.exe -NoProfile -ExecutionPolicy Bypass -File \"{scriptPath}\"\r\n");

            var workingDir = Path.GetDirectoryName(scriptPath);
            var task = Task.Run(() => ProcessUtility.Run(
                source: "dummy_in",
                target: "dummy_out",
                workingDirectory: workingDir,
                executableName: cmdWrapper));

            var completed = await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(20)));
            if (completed != task)
            {
                Assert.Fail("ProcessUtility.Run deadlocked when child filled stderr pipe buffer.");
            }

            var res = await task;
            Assert.True(res.Success, res.StandardError);
            Assert.True(res.StandardError.Length > 100_000);
            Assert.True(res.StandardOutput.Length > 20_000);
        }

        [Theory]
        [InlineData("KILO", 250.0, 250.0)]       // 250 kg -> 250 kg (SI base unit for mass is kg!)
        [InlineData(null, 250000.0, 250.0)]      // 250,000 g -> 250 kg
        [InlineData("MEGA", 0.25, 250.0)]        // 0.25 Mg (tonne) -> 250 kg
        public void IdsValidator_MassUnits_NormalizesToKilograms(string prefixName, double modelMassValue, double expectedIdsKg)
        {
            using var model = IfcStore.Create(ToolboxFiles.Credentials(), XbimSchemaVersion.Ifc4, XbimStoreType.InMemoryModel);
            using (var txn = model.BeginTransaction("Mass unit model"))
            {
                var project = SchemaEntityFactory.New<IIfcProject>(model, "IfcProject");
                project.GlobalId = NewGuidId();

                var massUnit = SchemaEntityFactory.New<IIfcSIUnit>(model, "IfcSIUnit");
                massUnit.UnitType = IfcUnitEnum.MASSUNIT;
                massUnit.Name = IfcSIUnitName.GRAM;
                if (prefixName != null)
                    massUnit.Prefix = Enum.Parse<IfcSIPrefix>(prefixName);

                var assignment = SchemaEntityFactory.New<IIfcUnitAssignment>(model, "IfcUnitAssignment");
                assignment.Units.Add(massUnit);
                project.UnitsInContext = assignment;

                var beam = SchemaEntityFactory.New<IIfcBeam>(model, "IfcBeam");
                beam.GlobalId = NewGuidId();
                beam.Name = "B1";

                var prop = SchemaEntityFactory.New<IIfcPropertySingleValue>(model, "IfcPropertySingleValue");
                prop.Name = "NetWeight";
                prop.NominalValue = new IfcMassMeasure(modelMassValue);

                var pset = SchemaEntityFactory.New<IIfcPropertySet>(model, "IfcPropertySet");
                pset.GlobalId = NewGuidId();
                pset.Name = "Pset_BeamCommon";
                pset.HasProperties.Add(prop);

                var rel = SchemaEntityFactory.New<IIfcRelDefinesByProperties>(model, "IfcRelDefinesByProperties");
                rel.GlobalId = NewGuidId();
                rel.RelatingPropertyDefinition = pset;
                rel.RelatedObjects.Add(beam);

                txn.Commit();
            }

            var ids = new IdsDocument
            {
                Info = new IdsInfo { Title = "Mass check" },
                Specifications =
                {
                    new IdsSpecification
                    {
                        Name = "Beam weighs 250 kg",
                        IfcVersions = { IdsIfcVersion.Ifc4 },
                        Applicability = new IdsApplicability { Entity = new IdsEntityFacet { Name = new IdsValue("IFCBEAM") } },
                        Requirements = new IdsRequirements
                        {
                            Properties =
                            {
                                new IdsPropertyFacet
                                {
                                    PropertySet = new IdsValue("Pset_BeamCommon"),
                                    BaseName = new IdsValue("NetWeight"),
                                    DataType = "IFCMASSMEASURE",
                                    Value = new IdsValue(expectedIdsKg.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                                },
                            },
                        },
                    },
                },
            };

            var validation = new IdsValidator().Validate(ids, model);
            var specResult = Assert.Single(validation.Specifications);
            Assert.Equal(IdsStatus.Pass, specResult.Status);
        }

        [Fact]
        public void Optimizer_MergesPointsCoincidingAfterRounding_AndPreservesOnlyOneProductRule()
        {
            var source = NewPath("OptimizerRules.ifc");
            using (var model = IfcStore.Create(ToolboxFiles.Credentials(), XbimSchemaVersion.Ifc4, XbimStoreType.InMemoryModel))
            {
                using (var txn = model.BeginTransaction("Setup duplicate shapes and near-coincident points"))
                {
                    var project = SchemaEntityFactory.New<IIfcProject>(model, "IfcProject");
                    project.GlobalId = NewGuidId();
                    var ctx = SchemaEntityFactory.New<IIfcGeometricRepresentationContext>(model, "IfcGeometricRepresentationContext");
                    ctx.ContextType = "Model";
                    ctx.CoordinateSpaceDimension = 3;
                    project.RepresentationContexts.Add(ctx);

                    // Two points that differ at the 6th decimal place -> identical at precision 4.
                    var p1 = PointFactory.CreatePoint(model, new List<double> { 10.000001, 20.0, 0.0 });
                    var p2 = PointFactory.CreatePoint(model, new List<double> { 10.000002, 20.0, 0.0 });
                    var pEnd = PointFactory.CreatePoint(model, new List<double> { 100.0, 20.0, 0.0 });

                    var line1 = SchemaEntityFactory.New<IIfcPolyline>(model, "IfcPolyline");
                    line1.Points.Add(p1);
                    line1.Points.Add(pEnd);

                    var line2 = SchemaEntityFactory.New<IIfcPolyline>(model, "IfcPolyline");
                    line2.Points.Add(p2);
                    line2.Points.Add(pEnd);

                    var rep1 = SchemaEntityFactory.New<IIfcShapeRepresentation>(model, "IfcShapeRepresentation");
                    rep1.ContextOfItems = ctx;
                    rep1.RepresentationIdentifier = "Axis";
                    rep1.RepresentationType = "Curve2D";
                    rep1.Items.Add(line1);

                    var rep2 = SchemaEntityFactory.New<IIfcShapeRepresentation>(model, "IfcShapeRepresentation");
                    rep2.ContextOfItems = ctx;
                    rep2.RepresentationIdentifier = "Axis";
                    rep2.RepresentationType = "Curve2D";
                    rep2.Items.Add(line2);

                    var pds1 = SchemaEntityFactory.New<IIfcProductDefinitionShape>(model, "IfcProductDefinitionShape");
                    pds1.Representations.Add(rep1);
                    var pds2 = SchemaEntityFactory.New<IIfcProductDefinitionShape>(model, "IfcProductDefinitionShape");
                    pds2.Representations.Add(rep2);

                    var wall1 = SchemaEntityFactory.New<IIfcWall>(model, "IfcWall");
                    wall1.GlobalId = NewGuidId();
                    wall1.Representation = pds1;

                    var wall2 = SchemaEntityFactory.New<IIfcWall>(model, "IfcWall");
                    wall2.GlobalId = NewGuidId();
                    wall2.Representation = pds2;

                    txn.Commit();
                }
                ToolboxFiles.Save(model, source);
            }

            // 1. Point-only rounding without entity merge must still coalesce p1 and p2 into ONE rounded point.
            var pointOnly = ConfigFactory.CreateConfigOptimize();
            pointOnly.OptimizePoint = true;
            pointOnly.PrecisionOpen = true;
            pointOnly.Precision = 4;
            pointOnly.MergeOpen = false;
            pointOnly.Suffix = "PointOnly";
            var pointOnlyOut = Assert.Single(OptimizerProcessor.Process(source, pointOnly).FilePaths);
            using (var res1 = IfcStore.Open(pointOnlyOut))
            {
                Assert.Equal(1, res1.Instances.OfType<IIfcCartesianPoint>().Count(p => Math.Abs(p.X - 10.0) < 1e-6));
            }

            // 2. Full entity merge must NOT merge IfcProductDefinitionShape across two walls (IFC WHERE rule OnlyOneProduct).
            var fullMerge = ConfigFactory.CreateConfigOptimize();
            fullMerge.OptimizePoint = true;
            fullMerge.PrecisionOpen = true;
            fullMerge.Precision = 4;
            fullMerge.MergeOpen = true;
            fullMerge.MergeReversedEntities = true;
            fullMerge.Suffix = "FullMerge";
            var fullOut = Assert.Single(OptimizerProcessor.Process(source, fullMerge).FilePaths);
            using (var res2 = IfcStore.Open(fullOut))
            {
                var walls = res2.Instances.OfType<IIfcWall>().ToList();
                Assert.Equal(2, walls.Count);
                Assert.NotSame(walls[0].Representation, walls[1].Representation);
                Assert.All(res2.Instances.OfType<IIfcProductDefinitionShape>(), pds => Assert.True(pds.ShapeOfProduct.Count() <= 1));
            }
        }

        [Fact]
        public void EntityPropertiesComparer_And_EntityReplacer_WorkForValueTypesAndMultipleTypes()
        {
            using var model = IfcStore.Create(ToolboxFiles.Credentials(), XbimSchemaVersion.Ifc4, XbimStoreType.InMemoryModel);
            using var txn = model.BeginTransaction("Test comparer and replacer");

            var c1 = SchemaEntityFactory.New<IIfcColourRgb>(model, "IfcColourRgb");
            c1.Red = 0.25; c1.Green = 0.5; c1.Blue = 0.75;
            var c2 = SchemaEntityFactory.New<IIfcColourRgb>(model, "IfcColourRgb");
            c2.Red = 0.25; c2.Green = 0.5; c2.Blue = 0.75;
            var c3 = SchemaEntityFactory.New<IIfcColourRgb>(model, "IfcColourRgb");
            c3.Red = 0.25; c3.Green = 0.5; c3.Blue = 0.80;

            Assert.True(c1.PropertiesEquals(c2));
            Assert.False(c1.PropertiesEquals(c3));

            // Reusing one EntityReplacer across IfcCartesianPoint and IfcDirection on IfcAxis2Placement3D.
            var pOld = PointFactory.CreatePoint(model, new List<double> { 1, 2, 3 });
            var pNew = PointFactory.CreatePoint(model, new List<double> { 1, 2, 3 });
            var dOld = PointFactory.CreateDirection(model, new List<double> { 0, 0, 1 });
            var dNew = PointFactory.CreateDirection(model, new List<double> { 0, 0, 1 });

            var placement = SchemaEntityFactory.New<IIfcAxis2Placement3D>(model, "IfcAxis2Placement3D");
            placement.Location = pOld;
            placement.Axis = dOld;

            var replacer = new EntityReplacer();
            replacer.ReplaceEntities(model, new IPersistEntity[] { pOld, pNew }, new Dictionary<IPersistEntity, IPersistEntity> { [pOld] = pNew });
            replacer.ReplaceEntities(model, new IPersistEntity[] { dOld, dNew }, new Dictionary<IPersistEntity, IPersistEntity> { [dOld] = dNew });

            Assert.Equal(pNew.EntityLabel, placement.Location.EntityLabel);
            Assert.Equal(dNew.EntityLabel, placement.Axis.EntityLabel);
            txn.RollBack();
        }

        [Fact]
        public void Anonymizer_ReplacesIfcIdentifier_ReadFileSchema_HandlesMultiline_And_CliSplit_HandlesNumericNames()
        {
            // 1. Multi-line STEP FILE_SCHEMA header.
            var multilineIfc = NewPath("MultilineHeader.ifc");
            File.WriteAllText(multilineIfc,
                "ISO-10303-21;\r\nHEADER;\r\nFILE_DESCRIPTION(('ViewDefinition'),'2;1');\r\n" +
                "FILE_NAME('test.ifc','2026-01-01T00:00:00',(''),(''),'','','');\r\n" +
                "FILE_SCHEMA(\r\n  ('IFC4X3_ADD2')\r\n);\r\nENDSEC;\r\nDATA;\r\nENDSEC;\r\nEND-ISO-10303-21;\r\n");
            Assert.Equal("IFC4X3_ADD2", IfcConvert.ReadFileSchema(multilineIfc));

            // 2. Anonymizer replaces IfcIdentifier property values (manufacturer codes / assembly marks).
            using (var model = IfcStore.Create(ToolboxFiles.Credentials(), XbimSchemaVersion.Ifc4, XbimStoreType.InMemoryModel))
            {
                IIfcPropertySingleValue idProp;
                using (var txn = model.BeginTransaction("Setup identifier prop"))
                {
                    var beam = SchemaEntityFactory.New<IIfcBeam>(model, "IfcBeam");
                    beam.GlobalId = NewGuidId();
                    beam.Name = "ACME-Girder";

                    idProp = SchemaEntityFactory.New<IIfcPropertySingleValue>(model, "IfcPropertySingleValue");
                    idProp.Name = "ArticleCode";
                    idProp.NominalValue = new IfcIdentifier("ACME-9988");

                    var pset = SchemaEntityFactory.New<IIfcPropertySet>(model, "IfcPropertySet");
                    pset.GlobalId = NewGuidId();
                    pset.Name = "Pset_ManufacturerTypeInformation";
                    pset.HasProperties.Add(idProp);

                    var rel = SchemaEntityFactory.New<IIfcRelDefinesByProperties>(model, "IfcRelDefinesByProperties");
                    rel.GlobalId = NewGuidId();
                    rel.RelatingPropertyDefinition = pset;
                    rel.RelatedObjects.Add(beam);

                    var cfg = ConfigFactory.CreateConfigAnonymize();
                    cfg.AnonymeProductInfo = true;
                    cfg.ReplaceAllInProductInfo();
                    cfg.Rules = new List<AnonymeRule> { new("IfcBeam", "ACME", "REDACTED") };
                    AnonymizerProcessor.Anonymize(model, cfg);
                    txn.Commit();
                }
                Assert.Equal("REDACTED-9988", idProp.NominalValue.ToString());
                Assert.Equal("IfcIdentifier", idProp.NominalValue.GetType().Name);
            }

            // 3. CLI split --by storey --item "1" selects the storey named "1", not entity #1!
            var numericStoreyIfc = NewPath("NumericStorey.ifc");
            File.Copy(LocalFiles.Ifc4_SampleHouse, numericStoreyIfc, overwrite: true);
            using (var setup = ToolboxFiles.Open(numericStoreyIfc))
            {
                using (var txn = setup.BeginTransaction("Rename storey to '1'"))
                {
                    var storey = setup.Instances.OfType<IIfcBuildingStorey>().First();
                    storey.Name = "1";
                    txn.Commit();
                }
                ToolboxFiles.Save(setup, numericStoreyIfc);
            }

            var outWriter = new StringWriter();
            var errWriter = new StringWriter();
            int exit = CliApp.Run(new[] { "split", numericStoreyIfc, "--by", "storey", "--item", "1" }, outWriter, errWriter);
            Assert.True(exit == ExitCodes.Success, errWriter.ToString());
            Assert.True(File.Exists(outWriter.ToString().Trim().Split('\n').Last().Trim()));
        }
    }
}
