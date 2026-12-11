using System.Reflection;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace TileCalculator
{
    public class App : IExternalApplication
    {
        public Result OnStartup(UIControlledApplication app)
        {
            RibbonPanel panel = app.CreateRibbonPanel("Tile Tools");
            string dll = Assembly.GetExecutingAssembly().Location;
            var help = new ContextualHelp(ContextualHelpType.Url,
                "https://github.com/naradtrupti/TileCalculator#readme");

            var calc = new PushButtonData("TileCalc", "Tile\nCalculator", dll, "TileCalculator.Command");
            calc.SetContextualHelp(help);
            panel.AddItem(calc);

            var about = new PushButtonData("TileAbout", "Help &&\nPrivacy", dll, "TileCalculator.About");
            about.SetContextualHelp(help);
            panel.AddItem(about);
            return Result.Succeeded;
        }

        public Result OnShutdown(UIControlledApplication app) => Result.Succeeded;
    }

    [Transaction(TransactionMode.ReadOnly)]
    public class About : IExternalCommand
    {
        public Result Execute(ExternalCommandData data, ref string message, ElementSet elements)
        {
            TaskDialog.Show("Help & Privacy",
                "Help: select rooms, then enter tile size, wastage and cost.\n\n" +
                "Privacy: this plugin does not collect or send any data. " +
                "It saves only the last used Excel file path on your computer.\n\n" +
                "Support: truptinarad06@gmail.com");
            return Result.Succeeded;
        }
    }
}
