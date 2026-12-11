using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace TileCalculator
{
    internal static class Dialogs
    {
        static Form Window(string title, int height, Control body, string okText)
        {
            var form = new Form
            {
                Text = title, ClientSize = new Size(620, height), StartPosition = FormStartPosition.CenterScreen,
                MinimizeBox = false, MaximizeBox = false
            };
            var ok = new Button { Text = okText, Dock = DockStyle.Bottom, Height = 34, DialogResult = DialogResult.OK };
            body.Dock = DockStyle.Fill;
            form.Controls.Add(body);
            form.Controls.Add(ok);
            form.AcceptButton = ok;
            return form;
        }

        public static List<T> SelectMany<T>(List<T> items, string title)
        {
            var list = new CheckedListBox { CheckOnClick = true };
            foreach (T item in items) list.Items.Add(item);
            using var form = Window(title, 420, list, "Next");
            return form.ShowDialog() == DialogResult.OK ? list.CheckedItems.Cast<T>().ToList() : null;
        }

        public static string Ask(string prompt, string value)
        {
            var panel = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, Padding = new Padding(10) };
            var box = new TextBox { Text = value, Width = 580 };
            panel.Controls.Add(new Label { Text = prompt, AutoSize = true, MaximumSize = new Size(580, 0) });
            panel.Controls.Add(box);
            using var form = Window("Tile Calculator", 150, panel, "OK");
            form.Shown += (s, e) => box.Focus();
            return form.ShowDialog() == DialogResult.OK ? box.Text : null;
        }

        public static void Report(string text, string title)
        {
            var box = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both, WordWrap = false, Text = text };
            using var form = Window(title, 420, box, "OK");
            form.ShowDialog();
        }

        public static string PickExcel()
        {
            using var d = new OpenFileDialog { Filter = "Excel (*.xlsx)|*.xlsx" };
            return d.ShowDialog() == DialogResult.OK ? d.FileName : null;
        }

        public static string SaveExcel(string name)
        {
            using var d = new SaveFileDialog { Filter = "Excel (*.xlsx)|*.xlsx", FileName = name };
            return d.ShowDialog() == DialogResult.OK ? d.FileName : null;
        }
    }
}
