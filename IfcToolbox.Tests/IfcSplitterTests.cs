using IfcToolbox.Core.Utilities;
using IfcToolbox.Tools.Configurations;
using IfcToolbox.Tools.Processors;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xbim.Ifc;
using Xbim.Ifc4.Interfaces;
using Xunit;

namespace IfcToolbox.Tests
{
    public class IfcSplitterTests
    {
        private static void AssertValidSplitOutput(string path, bool expectProducts = true)
        {
            Assert.True(File.Exists(path), $"Expected split output file {path}");
            Assert.True(new FileInfo(path).Length > 0);
            using var result = IfcStore.Open(path);
            Assert.Single(result.Instances.OfType<IIfcProject>());
            if (expectProducts)
                Assert.Contains(result.Instances.OfType<IIfcProduct>(), p => p is not IIfcSpatialStructureElement);
        }

        [Fact]
        public static void SplitByObjectType()
        {
            var filePath = LocalFiles.Ifc4_SampleHouse;
            var outputFolder = LocalFiles.TestOutputFolder;
            string outputFileName = ConsoleFile.GetOutputFileName(filePath, outputFolder, "");
            ConsoleFile.CreateCopyIfcFile(filePath, outputFileName);
            IConfigSplit config = ConfigFactory.CreateConfigSplit();
            config.SplitStrategy = SplitStrategy.ByObjectType;
            config.SelectedItems = new List<string> { "Chair - Dining" };
            config.Suffix = "SplitByObjectType";
            using var model = IfcStore.Open(outputFileName);
            var outputs = SplitterProcessor.Split(model, config, outputFileName);
            AssertValidSplitOutput(Assert.Single(outputs));
        }

        [Fact]
        public static void SplitByProduct()
        {
            var filePath = LocalFiles.Ifc4_SampleHouse;
            var outputFolder = LocalFiles.TestOutputFolder;
            string outputFileName = ConsoleFile.GetOutputFileName(filePath, outputFolder, "");
            ConsoleFile.CreateCopyIfcFile(filePath, outputFileName);
            IConfigSplit config = ConfigFactory.CreateConfigSplit();
            config.SplitStrategy = SplitStrategy.ByProduct;
            config.SelectedItems = new List<string> { "137" }; // Roof - ifc4_SampleHouse
            config.Suffix = "SplitByProduct";
            using var model = IfcStore.Open(outputFileName);
            var outputs = SplitterProcessor.Split(model, config, outputFileName);
            AssertValidSplitOutput(Assert.Single(outputs));
        }

        [Fact]
        public static void SplitDataOnly()
        {
            var filePath = LocalFiles.Ifc4_SampleHouse;
            var outputFolder = LocalFiles.TestOutputFolder;
            string outputFileName = ConsoleFile.GetOutputFileName(filePath, outputFolder, "");
            ConsoleFile.CreateCopyIfcFile(filePath, outputFileName);
            IConfigSplit config = ConfigFactory.CreateConfigSplit();
            config.SplitStrategy = SplitStrategy.DataOnly;
            config.Suffix = "SplitDataOnly";
            using var model = IfcStore.Open(outputFileName);
            var outputs = SplitterProcessor.Split(model, config, outputFileName);
            var outPath = Assert.Single(outputs);
            AssertValidSplitOutput(outPath);
            using var dataOnly = IfcStore.Open(outPath);
            Assert.Empty(dataOnly.Instances.OfType<IIfcShapeRepresentation>());
        }

        [Fact]
        public static void SplitBySite()
        {
            var filePath = LocalFiles.Ifc4_SampleHouse;
            var outputFolder = LocalFiles.TestOutputFolder;
            string outputFileName = ConsoleFile.GetOutputFileName(filePath, outputFolder, "");
            ConsoleFile.CreateCopyIfcFile(filePath, outputFileName);
            IConfigSplit config = ConfigFactory.CreateConfigSplit();
            config.SplitStrategy = SplitStrategy.BySite;
            config.SelectedItems = new List<string> { "82887" };
            using var model = IfcStore.Open(outputFileName);
            var outputs = SplitterProcessor.Split(model, config, outputFileName);
            AssertValidSplitOutput(Assert.Single(outputs));
        }

        [Fact]
        public static void SplitByBuilding()
        {
            var filePath = LocalFiles.Ifc4_SampleHouse;
            var outputFolder = LocalFiles.TestOutputFolder;
            string outputFileName = ConsoleFile.GetOutputFileName(filePath, outputFolder, "");
            ConsoleFile.CreateCopyIfcFile(filePath, outputFileName);
            IConfigSplit config = ConfigFactory.CreateConfigSplit();
            config.SplitStrategy = SplitStrategy.ByBuilding;
            config.SelectedItems = new List<string> { "118" };
            using var model = IfcStore.Open(outputFileName);
            var outputs = SplitterProcessor.Split(model, config, outputFileName);
            AssertValidSplitOutput(Assert.Single(outputs));
        }

        [Fact]
        public static void SplitByBuildingStorey()
        {
            var filePath = LocalFiles.Ifc4_SampleHouse;
            var outputFolder = LocalFiles.TestOutputFolder;
            string outputFileName = ConsoleFile.GetOutputFileName(filePath, outputFolder, "");
            ConsoleFile.CreateCopyIfcFile(filePath, outputFileName);
            IConfigSplit config = ConfigFactory.CreateConfigSplit();
            config.SplitStrategy = SplitStrategy.ByBuildingStorey;
            config.SelectedItems = new List<string> { "137", "131" };
            using var model = IfcStore.Open(outputFileName);
            var outputs = SplitterProcessor.Split(model, config, outputFileName);
            Assert.Equal(2, outputs.Count);
            Assert.All(outputs, p => AssertValidSplitOutput(p));
        }
    }
}
