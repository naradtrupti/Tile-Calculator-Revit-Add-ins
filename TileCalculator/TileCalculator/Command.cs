using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace TileCalculator
{
    [Transaction(TransactionMode.ReadOnly)]
    public class Command : IExternalCommand
    {
        const string Currency = "Rs. ";
        const string Title = "Room Area, Tile and Cost Calculator";
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        class RoomInfo
        {
            public string Number, Name;
            public double Area, Cost, RoomCost;
            public int Tiles;
            public override string ToString() =>
                FormattableString.Invariant($"{Number} | {Name} | {Area:F2} m2");
        }

        static string GetText(Element e, BuiltInParameter id, string fallback)
        {
            string v = e.get_Parameter(id)?.AsString();
            return string.IsNullOrWhiteSpace(v) ? fallback : v;
        }

        static bool TryNumber(string s, out double value) =>
            double.TryParse(s, NumberStyles.Float, Inv, out value)
            && double.IsFinite(value) && value >= 0;

        static Result Fail(string text)
        {
            TaskDialog.Show(Title, text);
            return Result.Cancelled;
        }

        public Result Execute(ExternalCommandData data, ref string message, ElementSet elements)
{
    try
    {
        return Run(data, ref message, elements);
    }
    catch (Exception e)
    {
        TaskDialog.Show("Tile Calculator", "Something went wrong:\n" + e.Message);
        return Result.Failed;
    }
}

Result Run(ExternalCommandData data, ref string message, ElementSet elements)
        {
            if (data.Application.ActiveUIDocument == null) return Fail("Open a project first.");
            Document doc = data.Application.ActiveUIDocument.Document;

            var all = new FilteredElementCollector(doc)
                .OfCategory(BuiltInCategory.OST_Rooms)
                .WhereElementIsNotElementType()
                .Cast<SpatialElement>()
                .ToList();

            var rooms = all.Where(r => r.Area > 0).Select(r => new RoomInfo
            {
                Number = GetText(r, BuiltInParameter.ROOM_NUMBER, "No number"),
                Name = GetText(r, BuiltInParameter.ROOM_NAME, "Unnamed"),
                Area = UnitUtils.ConvertFromInternalUnits(r.Area, UnitTypeId.SquareMeters)
            }).OrderBy(r => r.ToString(), StringComparer.Ordinal).ToList();

            if (rooms.Count == 0) return Fail("No rooms with calculated areas found.");

            List<RoomInfo> selected = Dialogs.SelectMany(rooms, "Select the rooms that need tiles");
            if (selected == null) return Result.Cancelled;

            var lines = new List<string> { "ROOM AREAS", "----------" };
            lines.AddRange(rooms.Select(r => r.ToString()));
            lines.Add(FormattableString.Invariant($"Total area: {rooms.Sum(r => r.Area):F2} m2"));

            double length = 0, width = 0, waste = 0;

            if (selected.Count > 0)
            {
                string size = Dialogs.Ask("Enter tile size in mm (length x width), e.g. 600x600:", "600x600");
                if (size == null) return Result.Cancelled;
                string[] parts = size.ToLowerInvariant().Replace('*', 'x').Split('x');
                if (parts.Length < 2 || !TryNumber(parts[0], out length) || !TryNumber(parts[1], out width)
                    || length <= 0 || width <= 0)
                    return Fail("Please enter the tile size like 600x600.");

                string wasteText = Dialogs.Ask("Enter wastage percentage (0 for none):", "5");
                if (wasteText == null) return Result.Cancelled;
                if (!TryNumber(wasteText, out waste)) return Fail("Please enter a valid wastage percentage.");

                foreach (RoomInfo r in selected)
                {
                    string cost = Dialogs.Ask($"Cost per tile for room {r}\n(0 to skip cost for this room):", "0");
                    if (cost == null) return Result.Cancelled;
                    if (!TryNumber(cost.Replace(",", ""), out r.Cost))
                        return Fail("Please enter a valid cost per tile, e.g. 85.50.");
                    double tileArea = (length / 1000.0) * (width / 1000.0);
                    r.Tiles = (int)Math.Ceiling(r.Area * (1 + waste / 100.0) / tileArea);
                    r.RoomCost = r.Tiles * r.Cost;
                }

                bool showCost = selected.Any(r => r.Cost > 0);
                lines.Add("");
                lines.Add("TILES REQUIRED");
                lines.Add(FormattableString.Invariant($"Tile size: {length:F0} x {width:F0} mm | Wastage: {waste:F1}%"));
                lines.Add("----------");
                foreach (RoomInfo r in selected)
                {
                    string line = $"{r} | {r.Tiles} tiles";
                    if (showCost)
                        line += FormattableString.Invariant($" x {Currency}{r.Cost:N2} = {Currency}{r.RoomCost:N2}");
                    lines.Add(line);
                }
                lines.Add("----------");
                lines.Add(FormattableString.Invariant($"Tiled area: {selected.Sum(r => r.Area):F2} m2"));
                lines.Add($"Total tiles: {selected.Sum(r => r.Tiles)}");
                if (showCost)
                    lines.Add(FormattableString.Invariant($"TOTAL COST: {Currency}{selected.Sum(r => r.RoomCost):N2}"));
            }

            int skipped = all.Count - rooms.Count;
            if (skipped > 0)
            {
                lines.Add("");
                lines.Add($"Skipped {skipped} room(s) with no area (not placed or not enclosed).");
            }
            Dialogs.Report(string.Join(Environment.NewLine, lines), Title);

            if (selected.Count > 0)
                Export(doc.Title, selected, FormattableString.Invariant($"{length:F0} x {width:F0}"), waste);

            return Result.Succeeded;
        }

        static void Export(string project, List<RoomInfo> selected, string size, double waste)
        {
            string store = Path.Combine(Environment.GetFolderPath(
                Environment.SpecialFolder.ApplicationData), "TileCalculator", "last.txt");
            string last = File.Exists(store) ? File.ReadAllText(store) : "";

            var choices = new List<string> { "Create new Excel file", "Add to an existing Excel file", "Don't export" };
            if (File.Exists(last)) choices.Insert(0, "Add to last used file");

            var dialog = new TaskDialog("Export to Excel") { MainInstruction = "Do you want to export this data to Excel?" };
            for (int i = 0; i < choices.Count; i++)
                dialog.AddCommandLink((TaskDialogCommandLinkId)((int)TaskDialogCommandLinkId.CommandLink1 + i), choices[i]);

            int index = (int)dialog.Show() - (int)TaskDialogCommandLinkId.CommandLink1;
            if (index < 0 || index >= choices.Count) return;
            string choice = choices[index];

            bool isNew = choice == "Create new Excel file";
            string path = null;
            if (choice == "Add to last used file") path = last;
            else if (choice == "Add to an existing Excel file") path = Dialogs.PickExcel();
            else if (isNew) path = Dialogs.SaveExcel("Tile_Estimate");
            if (path == null) return;

            Type excelType = Type.GetTypeFromProgID("Excel.Application");
            if (excelType == null)
            {
                TaskDialog.Show("Export to Excel", "Microsoft Excel is not installed, so the export could not be done.");
                return;
            }

            dynamic xl = null, wb = null;
            try
            {
                xl = Activator.CreateInstance(excelType);
                xl.Visible = false;
                xl.DisplayAlerts = false;
                wb = isNew ? xl.Workbooks.Add() : xl.Workbooks.Open(path);
                dynamic ws = wb.ActiveSheet;

                void Put(int row, params object[] values)
                {
                    for (int i = 0; i < values.Length; i++)
                        ws.Cells[row, i + 1].Value2 = values[i];
                }

                dynamic used = ws.UsedRange;
                int lastRow = (int)used.Row + (int)used.Rows.Count - 1;
                if (lastRow == 1 && ws.Cells[1, 1].Value2 == null) lastRow = 0;

                int next = lastRow + 2; // one blank row between exports
                if (lastRow == 0)
                {
                    Put(1, "Date", "Project", "Room Number", "Room Name", "Area (m2)", "Tile Size (mm)",
                        "Wastage (%)", "Cost per Tile", "Tiles", "Room Cost");
                    next = 2;
                }

                string now = DateTime.Now.ToString("dd-MM-yyyy HH:mm", Inv);
                foreach (RoomInfo r in selected)
                    Put(next++, now, project, r.Number, r.Name, Math.Round(r.Area, 2), size,
                        waste, r.Cost, r.Tiles, Math.Round(r.RoomCost, 2));

                Put(next, "TOTAL", "", "", "", Math.Round(selected.Sum(r => r.Area), 2), "", "", "",
                    selected.Sum(r => r.Tiles), Math.Round(selected.Sum(r => r.RoomCost), 2));

                if (isNew) wb.SaveAs(path, 51);
                else wb.Save();

                Directory.CreateDirectory(Path.GetDirectoryName(store));
                File.WriteAllText(store, path);
                TaskDialog.Show("Export to Excel", "Exported to:\n" + path);
            }
            catch (Exception e)
            {
                TaskDialog.Show("Export to Excel",
                    "Could not export to Excel.\nIf the file is open in Excel, close it and try again.\n\n" + e.Message);
            }
            finally
            {
                try { if (wb != null) wb.Close(false); } catch { }
                try { if (xl != null) { xl.Quit(); Marshal.FinalReleaseComObject(xl); } } catch { }
            }
        }
    }
}
