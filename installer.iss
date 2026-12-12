[Setup]
AppName=TileCalculator
AppVersion=1.3
DefaultDirName={localappdata}\TileCalculator
UsePreviousAppDir=no
DisableDirPage=yes
PrivilegesRequired=lowest
OutputBaseFilename=TileCalculatorSetup

[Files]
Source: "TileCalculator.addin"; DestDir: "{userappdata}\Autodesk\Revit\Addins\2025"
Source: "bin\2025\TileCalculator.dll"; DestDir: "{userappdata}\Autodesk\Revit\Addins\2025\TileCalculator"
Source: "TileCalculator.addin"; DestDir: "{userappdata}\Autodesk\Revit\Addins\2026"
Source: "bin\2026\TileCalculator.dll"; DestDir: "{userappdata}\Autodesk\Revit\Addins\2026\TileCalculator"
Source: "TileCalculator.addin"; DestDir: "{userappdata}\Autodesk\Revit\Addins\2027"
Source: "bin\2027\TileCalculator.dll"; DestDir: "{userappdata}\Autodesk\Revit\Addins\2027\TileCalculator"