using System;
using System.Collections.Generic;
using System.Linq;
using Xbim.Common;
using Xbim.Ifc4.Interfaces;

namespace IfcToolbox.Core.Ids.Validation
{
    /// <summary>
    /// Converts measured values from a model's own units into the SI base units IDS compares
    /// against. "Numerical measure values are represented in IDS files using SI units. When
    /// IFC models are verified, their values need to be converted to the default unit before
    /// comparison" - IDS user manual, units.
    /// <para>
    /// A model drawn in millimetres reports a length of 1000; the same length expressed the
    /// way IDS expects is 1. Without this step every numeric property check on a millimetre
    /// model would fail.
    /// </para>
    /// <para>
    /// Covers the SI units and conversion based units of the seven base quantities and their
    /// square and cubic forms. Derived units (IfcDerivedUnit) are not converted; values using
    /// them are compared as written.
    /// </para>
    /// </summary>
    public class IdsUnitConverter
    {
        private readonly Dictionary<string, (double Factor, double Offset)> _conversionsByUnitType =
            new Dictionary<string, (double Factor, double Offset)>(StringComparer.OrdinalIgnoreCase);

        private static readonly Dictionary<string, string> MeasureToUnitType =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["IFCLENGTHMEASURE"] = "LENGTHUNIT",
                ["IFCPOSITIVELENGTHMEASURE"] = "LENGTHUNIT",
                ["IFCNONNEGATIVELENGTHMEASURE"] = "LENGTHUNIT",
                ["IFCAREAMEASURE"] = "AREAUNIT",
                ["IFCVOLUMEMEASURE"] = "VOLUMEUNIT",
                ["IFCMASSMEASURE"] = "MASSUNIT",
                ["IFCTIMEMEASURE"] = "TIMEUNIT",
                ["IFCPLANEANGLEMEASURE"] = "PLANEANGLEUNIT",
                ["IFCPOSITIVEPLANEANGLEMEASURE"] = "PLANEANGLEUNIT",
                ["IFCSOLIDANGLEMEASURE"] = "SOLIDANGLEUNIT",
                ["IFCTHERMODYNAMICTEMPERATUREMEASURE"] = "THERMODYNAMICTEMPERATUREUNIT",
                ["IFCELECTRICCURRENTMEASURE"] = "ELECTRICCURRENTUNIT",
                ["IFCLUMINOUSINTENSITYMEASURE"] = "LUMINOUSINTENSITYUNIT",
                ["IFCAMOUNTOFSUBSTANCEMEASURE"] = "AMOUNTOFSUBSTANCEUNIT",
            };

        /// <summary>How many times the SI prefix multiplies the base unit.</summary>
        private static readonly Dictionary<string, double> PrefixFactors =
            new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase)
            {
                ["EXA"] = 1e18, ["PETA"] = 1e15, ["TERA"] = 1e12, ["GIGA"] = 1e9,
                ["MEGA"] = 1e6, ["KILO"] = 1e3, ["HECTO"] = 1e2, ["DECA"] = 1e1,
                ["DECI"] = 1e-1, ["CENTI"] = 1e-2, ["MILLI"] = 1e-3, ["MICRO"] = 1e-6,
                ["NANO"] = 1e-9, ["PICO"] = 1e-12, ["FEMTO"] = 1e-15, ["ATTO"] = 1e-18,
            };

        public IdsUnitConverter(IModel model)
        {
            var assignment = model?.Instances.OfType<IIfcUnitAssignment>().FirstOrDefault();
            if (assignment == null)
                return;

            foreach (var unit in assignment.Units)
            {
                var unitType = UnitTypeOf(unit);
                if (unitType == null)
                    continue;
                var conversion = ConversionOf(unit);
                if (conversion.HasValue)
                    _conversionsByUnitType[unitType] = conversion.Value;
            }
        }

        /// <summary>
        /// Value in SI base units, or the value unchanged when its unit is not known.
        /// </summary>
        public double Convert(double value, string measureName, IIfcUnit explicitUnit = null)
        {
            if (explicitUnit != null)
            {
                var explicitConversion = ConversionOf(explicitUnit);
                if (explicitConversion.HasValue)
                    return value * explicitConversion.Value.Factor + explicitConversion.Value.Offset;
            }

            if (measureName == null || !MeasureToUnitType.TryGetValue(measureName, out var unitType))
                return value;
            return _conversionsByUnitType.TryGetValue(unitType, out var conv)
                ? value * conv.Factor + conv.Offset
                : value;
        }

        /// <summary>True when the measure is one this converter knows how to normalise.</summary>
        public static bool IsConvertible(string measureName) =>
            measureName != null && MeasureToUnitType.ContainsKey(measureName);

        private static string UnitTypeOf(IIfcUnit unit)
        {
            switch (unit)
            {
                case IIfcNamedUnit named:
                    return named.UnitType.ToString();
                default:
                    return null;
            }
        }

        /// <summary>Multiplier and additive offset that take a value in this unit to the SI base unit.</summary>
        private static (double Factor, double Offset)? ConversionOf(IIfcUnit unit, int depth = 0)
        {
            if (depth > 4)
                return null;

            switch (unit)
            {
                case IIfcSIUnit si:
                    var unitName = si.Name.ToString();
                    // The SI base unit of mass (and IDS standard unit for IFCMASSMEASURE) is the
                    // kilogram (kg), whereas IFC expresses mass through IfcSIUnitName.GRAM:
                    // 1 GRAM = 1e-3 kg, and KILO + GRAM = 1e3 * 1e-3 = 1 kg.
                    double baseFactor = string.Equals(unitName, "GRAM", StringComparison.OrdinalIgnoreCase) ? 1e-3 : 1d;
                    double prefixFactor = 1d;
                    if (si.Prefix != null && PrefixFactors.TryGetValue(si.Prefix.ToString(), out var prefix))
                        prefixFactor = Math.Pow(prefix, DimensionOf(unitName));
                    double offset = string.Equals(unitName, "DEGREE_CELSIUS", StringComparison.OrdinalIgnoreCase) ? 273.15 : 0d;
                    return (baseFactor * prefixFactor, offset);

                case IIfcConversionBasedUnitWithOffset withOffset:
                    var offsetBase = ConversionOf(withOffset.ConversionFactor?.UnitComponent, depth + 1) ?? (1d, 0d);
                    if (withOffset.ConversionFactor?.ValueComponent == null)
                        return null;
                    if (!double.TryParse(IdsFacetMatcher.ToText(withOffset.ConversionFactor.ValueComponent),
                            System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture, out var scaleComp))
                        return null;
                    // IFC definition: (value + ConversionOffset) * ValueComponent, then into SI base.
                    double totalFactor = scaleComp * offsetBase.Factor;
                    double totalOffset = (double)withOffset.ConversionOffset * totalFactor + offsetBase.Offset;
                    return (totalFactor, totalOffset);

                case IIfcConversionBasedUnit conversion:
                    var measureWithUnit = conversion.ConversionFactor;
                    if (measureWithUnit?.ValueComponent == null)
                        return null;
                    if (!double.TryParse(IdsFacetMatcher.ToText(measureWithUnit.ValueComponent),
                            System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture, out var component))
                        return null;
                    var baseConv = ConversionOf(measureWithUnit.UnitComponent, depth + 1) ?? (1d, 0d);
                    return (component * baseConv.Factor, baseConv.Offset);

                default:
                    return null;
            }
        }

        /// <summary>Exponent the SI prefix is raised to, from the unit name.</summary>
        private static int DimensionOf(string siUnitName)
        {
            if (siUnitName == null)
                return 1;
            if (siUnitName.StartsWith("SQUARE_", StringComparison.OrdinalIgnoreCase))
                return 2;
            if (siUnitName.StartsWith("CUBIC_", StringComparison.OrdinalIgnoreCase))
                return 3;
            return 1;
        }
    }
}
