# IFC Toolbox user guide

[Tiếng Việt](huong-dan.md)

IFC Toolbox is a desktop app with seven tools for IFC files: Optimizer, Relocator, Splitter, Combiner,
Converter, Anonymizer and Validator. It reads IFC2X3, IFC4 and IFC 4.3 models, works on your own
computer and never changes the file you open: every tool writes a new file next to it.

## Install

Download from [Releases](https://github.com/TrungVuDuy/tvd-ifcToolBox/releases):

- **IfcToolbox-setup-win-x64.exe**: installs for your user without administrator rights, with a
  Start menu entry and an uninstaller in Settings > Apps. It can add IFC Toolbox to "Open with" for
  `.ifc` and `.ids` files.
- **IfcToolbox-app-win-x64.zip**: the same app without installing. Unzip it anywhere and run
  `IfcToolbox.exe`.

Windows 10 version 1809 or later, 64-bit. Nothing else is needed. While the app is not code signed,
Windows may say it protected your PC: choose **More info**, then **Run anyway**.

## Everywhere in the app

- **Adding files.** Click the dashed area to pick files, or drop them on it. Each file shows its IFC
  version (IFC2X3, IFC4, IFC 4.3), date and size. The bin icon removes one file, **Reset imported
  files** removes them all.
- **Running.** The red button at the bottom right runs the tool. Left of it the app says what is
  still missing, what it is doing, and how long it took. Long runs can be cancelled.
- **Results.** Written files are listed with buttons to open them or show them in their folder.
- **Settings.** Light or dark theme, the interface language (English or Vietnamese, or the Windows
  display language), which IfcConvert the Converter uses, and clearing the cache.

## IFC Optimizer

Makes a file smaller without changing what it describes.

1. Add one or more models.
2. **Merge duplicate entities** (on by default) merges identical points, directions, colours and,
   with **All related entities**, whatever refers to them. This loses nothing.
3. **Round coordinates** rounds every coordinate to the chosen number of decimal places in the
   model's unit. This saves the most but moves geometry slightly: keep 3 or more places for a model
   in millimetres, 6 or more in metres.
4. **Keep the old entity labels** keeps `#123` as `#123`, handy when comparing with the original.

The result is `<name>_Optimized.ifc`, with the size before and after.

## IFC Relocator

Moves a model in space, or describes where it is on the map. The cards at the top show where the
model is now: its world coordinate system, its site placement and its georeferencing.

- **Align to another model**: add a second model and take its world coordinate system, its site
  placement, or both. Use it to make discipline models line up.
- **Enter placement**: type a new origin and a rotation about Z for either coordinate system.
- **Georeference** (IFC4 and IFC 4.3): name the projected CRS (for example `EPSG:32648` for
  UTM zone 48N), and give the eastings, northings and height of the model's origin, the rotation of
  the x axis from east and the scale. The geometry is not moved.
- **Change length unit**: rewrite every length in millimetres, centimetres or metres. The model
  keeps its size and place.

The cards under the result show where the new file ended up.

## IFC Splitter

Writes part of a model to new files.

1. Add a model and choose a split mode. Modes the model has nothing for are greyed out.
2. Tick what to extract in the tree:
   - **Split by object**: products, a whole storey or a whole class, into one file. The spatial
     structure above them comes along.
   - **Split by type**: every product of the ticked object types, into one file.
   - **Split data only**: the whole model without geometry. Nothing to tick.
   - **Split by site / building / level**: one file per ticked item.
   - **Split by facility / facility part** (IFC 4.3): one file per road, railway, bridge or marine
     facility, or per part such as a carriageway, a track or a deck.
3. Click **Split IFC**.

## IFC Combiner

Puts several models into one file with one project, for example architecture, structure and MEP.

1. Add two or more models of the same IFC version. The first is the base: its project, units,
   coordinate system and true north are kept. Move a file up to make it the base.
2. Options:
   - **Merge sites, buildings and storeys with the same name**: discipline models exported
     separately share storey names but not GlobalIds. Only elements placed exactly alike are
     merged, so nothing moves.
   - **Copy an element found in several files once**: an element with the same GlobalId in two
     files is the same object.
   - **Convert files in another unit**: a model in metres combined with a base in millimetres is
     scaled first.
3. Click **Combine IFC**. The result is `<base name>_Combined.ifc`, with a report of what was
   merged, kept apart, skipped and renewed.

## IFC Converter

Converts models with IfcOpenShell's IfcConvert (0.8.5 is bundled): glTF (`.glb`), OBJ, Collada,
STEP, IGES, XML, SVG floor plans, IFC, xeokit JSON, RDF Turtle and HDF5.

1. Add one or more models and pick a target format.
2. **Filter by IFC types**: off converts everything except openings (and spaces in 3D formats);
   on lists the classes in the models to tick.
3. Options: how elements are named, which coordinate system to use, applying placements to the
   geometry, moving the model to the origin. Options a format does not support are left out.
4. Click **Convert IFC**. Files are written next to each model. When IfcConvert reports warnings
   they are in a `.log.txt` file beside the result.

Another IfcConvert can be chosen under Settings > IfcConvert.

## IFC Anonymizer

Removes who made a model, and optionally product names and brands, before you share it.

1. Add a model.
2. **Remove who made the model** removes the owner history and the ticked kinds of information:
   people, organisations, roles, addresses, phone numbers and e-mail, the authoring application
   and the file header.
3. **Replace product names and brands**: tick object types in the tree, add them as rules, and
   edit the text to find and its replacement. Choose where to replace: name, object type, type
   properties, product properties.
4. Click **Anonymize IFC**. The result comes with a log of every value that was changed or removed.

## IFC Validator

Checks a model against requirements, from an IDS file or from the buildingSMART Data Dictionary.

**With an IDS file**

1. Add the model, keep **IDS file** selected, and add one or more `.ids` files (IDS 1.0). Each shows
   how many specifications it has; an unreadable file says why in red.
2. Click **Validate IFC**.

**With bSDD** (needs an internet connection)

1. Add the model and choose **buildingSMART Data Dictionary**.
2. Choose a dictionary (the IFC 4.3 dictionary by default), search for a class, for example
   `wall`, and click a result to add it.
3. Tick the properties every matching object must have. For an IFC class nothing is ticked and
   its Common property set is opened for you to pick from; for other dictionaries everything is
   ticked. **Also check values against the allowed values** checks the values too.
4. Click **Validate IFC**. **Save as IDS…** writes what you picked as an IDS file, to reuse or to
   send to whoever makes the model.

**Reading the results.** A verdict on top, then one row per specification, failures first: ✗ failed,
✓ passed, — not applicable (nothing in the model is in its scope). Open a row to see each failing
object with its label, class, name, GlobalId and why it failed; up to 200 per specification.
**Export CSV** and **Export text report** write them all.

An IDS specification only applies to the IFC versions in its `ifcVersion`; one written for `IFC4`
alone is skipped for an IFC 4.3 model.

## Command line

The same tools without the app, for scripts and CI: download `ifctoolbox-cli-win-x64.zip` from
Releases and run `ifctoolbox --help`. See the [README](../README.md#command-line).

## Problems

If the app closes unexpectedly it writes why in `%LOCALAPPDATA%\IfcToolbox\crash.log`. Please
[open an issue](https://github.com/TrungVuDuy/tvd-ifcToolBox/issues) with that file and, if you can,
the model or a smaller one that shows the problem.
