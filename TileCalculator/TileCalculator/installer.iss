[Setup]
AppName=TileCalculator
AppVersion=1.1
DefaultDirName={localappdata}\TileCalculator
UsePreviousAppDir=no
DisableDirPage=yes
PrivilegesRequired=lowest
OutputBaseFilename=TileCalculatorSetup

[Files]
Source: "TileCalculator.addin"; DestDir: "{userappdata}\Autodesk\Revit\Addins\2026"
Source: "bin\Release\net8.0-windows\TileCalculator.dll"; DestDir: "{userappdata}\Autodesk\Revit\Addins\2026\TileCalculator"
Source: "TileCalculator.addin"; DestDir: "{userappdata}\Autodesk\Revit\Addins\2027"
Source: "bin\Release\net8.0-windows\TileCalculator.dll"; DestDir: "{userappdata}\Autodesk\Revit\Addins\2027\TileCalculator"