; Inno Setup script for the IFC Toolbox desktop app (https://jrsoftware.org/isinfo.php, 6.4 or later).
;
; Packs a published app folder into IfcToolbox-setup-win-x64.exe. build-installer.ps1 beside this
; file runs it (and installs Inno Setup when it is missing):
;   dotnet publish IfcToolbox.App -c Release -p:DebugType=none -o publish/IfcToolbox-app-win-x64
;   ./installer/build-installer.ps1 -Version 2.0.0-preview.3
;
; Installs for the current user without administrator rights; the first page offers to install
; for all users instead. Settings in %LOCALAPPDATA%\IfcToolbox are kept on uninstall.

#ifndef AppVersion
  #define AppVersion "0.0.0-dev"
#endif
; Windows file versions are numbers only: 2.0.0 for 2.0.0-preview.3.
#ifndef FileVersion
  #define FileVersion "0.0.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\publish\IfcToolbox-app-win-x64"
#endif

[Setup]
; Identifies the app across versions, so a new setup upgrades the installed one. Never change it.
AppId={{88238EC5-C89B-46DB-BE83-04283DC1DE14}
AppName=IFC Toolbox
AppVersion={#AppVersion}
AppVerName=IFC Toolbox {#AppVersion}
AppPublisher=IfcToolbox contributors
AppPublisherURL=https://github.com/TrungVuDuy/tvd-ifcToolBox
AppSupportURL=https://github.com/TrungVuDuy/tvd-ifcToolBox/issues
AppUpdatesURL=https://github.com/TrungVuDuy/tvd-ifcToolBox/releases
AppCopyright=Copyright (c) 2021 Yousheng Wang and contributors
VersionInfoVersion={#FileVersion}
VersionInfoDescription=IFC Toolbox setup

PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
DefaultDirName={autopf}\IFC Toolbox
DefaultGroupName=IFC Toolbox
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
; Windows 10 1809, the oldest the Windows App SDK supports.
MinVersion=10.0.17763

LicenseFile=..\LICENSE
SetupIconFile=..\IfcToolbox.App\Assets\AppIcon.ico
UninstallDisplayIcon={app}\IfcToolbox.exe
UninstallDisplayName=IFC Toolbox
WizardStyle=modern
; Closes a running IFC Toolbox before files are replaced.
CloseApplications=yes
ChangesAssociations=yes

OutputBaseFilename=IfcToolbox-setup-win-x64
Compression=lzma2/max
SolidCompression=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
Name: "openwith"; Description: "Offer IFC Toolbox under ""Open with"" for .ifc and .ids files"; GroupDescription: "File types:"

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\IFC Toolbox"; Filename: "{app}\IfcToolbox.exe"
Name: "{autodesktop}\IFC Toolbox"; Filename: "{app}\IfcToolbox.exe"; Tasks: desktopicon

[Registry]
; Adds IFC Toolbox to "Open with" without taking over the default program for these files.
Root: HKA; Subkey: "Software\Classes\IfcToolbox.ifc"; ValueType: string; ValueName: ""; ValueData: "IFC model"; Flags: uninsdeletekey; Tasks: openwith
Root: HKA; Subkey: "Software\Classes\IfcToolbox.ifc\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\IfcToolbox.exe,0"; Tasks: openwith
Root: HKA; Subkey: "Software\Classes\IfcToolbox.ifc\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\IfcToolbox.exe"" ""%1"""; Tasks: openwith
Root: HKA; Subkey: "Software\Classes\.ifc\OpenWithProgids"; ValueType: string; ValueName: "IfcToolbox.ifc"; ValueData: ""; Flags: uninsdeletevalue; Tasks: openwith
Root: HKA; Subkey: "Software\Classes\IfcToolbox.ids"; ValueType: string; ValueName: ""; ValueData: "Information Delivery Specification"; Flags: uninsdeletekey; Tasks: openwith
Root: HKA; Subkey: "Software\Classes\IfcToolbox.ids\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\IfcToolbox.exe,0"; Tasks: openwith
Root: HKA; Subkey: "Software\Classes\IfcToolbox.ids\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\IfcToolbox.exe"" ""%1"""; Tasks: openwith
Root: HKA; Subkey: "Software\Classes\.ids\OpenWithProgids"; ValueType: string; ValueName: "IfcToolbox.ids"; ValueData: ""; Flags: uninsdeletevalue; Tasks: openwith

[Run]
Filename: "{app}\IfcToolbox.exe"; Description: "{cm:LaunchProgram,IFC Toolbox}"; Flags: nowait postinstall skipifsilent
