using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using XferHelper;

namespace XferSuite.Apps.InlinePositions
{
    /// <summary>
    /// Where the window's numbers came from: the facts of each file read, the checks of the
    /// positions, and the footer every export carries so a result can be traced to its inputs
    /// </summary>
    public partial class MetroGraphs
    {
        /// <summary>Everything read the last time the files were read, before the filters</summary>
        private Provenance.Input _Input;

        /// <summary>The facts of each file, from the last time the files were read</summary>
        private Provenance.FileFacts[] _Files;

        /// <summary>Checks of the positions as read and filtered, before anything rescores them</summary>
        private Provenance.Checks _Checks;

        /// <summary>The data filters in use, each a field, comparison and value</summary>
        private string[][] _Filters = new string[0][];

        /// <summary>
        /// Reads the files and keeps the positions the filters keep, with the files' facts and the
        /// positions' checks. Nothing changes if a filter can't be applied.
        /// </summary>
        /// <returns>Everything read, before the filters</returns>
        private Metro.ReadResult LoadData(string[][] filters)
        {
            Provenance.Input input = Provenance.readAll(_Paths);
            Metro.Position[] raw = Metro.filterData(filters, input.Data.Positions);
            _Input = input;
            _Files = input.Files;
            _Filters = filters;
            _Raw = raw;
            _Checks = Provenance.check(raw);
            return input.Data;
        }

        private static string AppVersion => string.Format(CultureInfo.InvariantCulture, "{0}.{1}", MainMenu.MajorVersion, MainMenu.MinorVerson);

        private static string Number(float value) => value.ToString(CultureInfo.InvariantCulture);

        private static string OnOff(bool value) => value ? "on" : "off";

        private string[] Footer(IEnumerable<string> parameters, Tuple<int, int> disagreements) =>
            Provenance.footer(_Files, _Checks, parameters.ToArray(), _Filters, disagreements.Item1, disagreements.Item2, AppVersion, DateTimeOffset.Now);

        /// <summary>The footer for Save Summary, whose numbers depend on the thresholds and targets</summary>
        private string[] SummaryFooter() => Footer(
            new[]
            {
                "Threshold X " + Number(ThresholdX) + " µm",
                "Threshold Y " + Number(ThresholdY) + " µm",
                "Target 3σ " + Number(TargetSigma) + " µm",
                "Target yield " + Number(TargetYield) + " %",
            },
            Provenance.disagreements(ThresholdX, ThresholdY, _Checks));

        /// <summary>
        /// The footer for the Quality tab's exports, whose numbers depend on the print settings.
        /// The tool's verdict isn't compared, as the print thresholds are around the median error.
        /// </summary>
        /// <param name="plot">Whether it is for the plot, which shows only the selected prints</param>
        private string[] PrintFooter(bool plot)
        {
            List<string> parameters = new List<string>();
            if (plot) parameters.Add("Plot " + Label(PlotType));
            parameters.Add("Print threshold X " + Number(PrintThresholdX) + " µm");
            parameters.Add("Print threshold Y " + Number(PrintThresholdY) + " µm");
            parameters.Add("Remove median error " + OnOff(RemoveMedianError));
            parameters.Add("Remove fitted transform " + OnOff(RemoveFittedTransform));
            if (plot && PlotType == Vectors) parameters.Add("Vector magnitude " + Number(VectorMagnitude) + "×");
            if (plot && PlotType == Angle) parameters.Add("Angle magnitude " + Number(AngleMagnitude) + "×");
            if (ColorByEntropy) parameters.Add("Color by entropy on");
            if (plot)
                parameters.Add(PrintList.SelectedIndices.Count == 0
                    ? "Prints: all"
                    : "Prints " + string.Join(" ", ShownPrints().Select(i => (i + 1).ToString(CultureInfo.InvariantCulture))));
            return Footer(parameters, Tuple.Create(0, 0));
        }

        /// <summary>Everything the window's numbers depend on, as the result JSON records them</summary>
        private Report.Parameters ResultParameters() => new Report.Parameters(
            ThresholdX, ThresholdY, TargetSigma, TargetYield, _Filters,
            PrintThresholdX, PrintThresholdY, RemoveMedianError, RemoveFittedTransform);

        /// <summary>
        /// Writes the result JSON beside an exported image, with the image's name and .json, from
        /// the data the window read. It is what xfersuite inline analyze writes for the same files
        /// and parameters, and xfersuite inline verify can check it against the files.
        /// The save dialog only asks about the image, so this asks before replacing a .json.
        /// </summary>
        private void SaveResult(string imagePath)
        {
            string resultPath = Path.ChangeExtension(imagePath, ".json");
            if (File.Exists(resultPath) && MessageBox.Show(
                    Path.GetFileName(resultPath) + " already exists." + Environment.NewLine + "Do you want to replace it?",
                    "XferSuite", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;

            Report.Run run = Report.ofInput(_Input, ResultParameters());
            try
            {
                File.WriteAllText(resultPath, Report.resultText(run, AppVersion, DateTimeOffset.Now), new UTF8Encoding(false));
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show(
                    "The image was saved, but the result (" + Path.GetFileName(resultPath) + ") wasn't." +
                    Environment.NewLine + Environment.NewLine + ex.Message,
                    "XferSuite", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        /// <summary>A copy of the image with the lines written under it, wrapped to its width</summary>
        private static Bitmap WithFooter(Bitmap image, string[] lines)
        {
            const int margin = 8;
            string text = string.Join(Environment.NewLine, lines);
            int textWidth = Math.Max(1, image.Width - (2 * margin));

            using (Font font = new Font("Segoe UI", 9F))
            {
                int textHeight;
                using (Graphics measure = Graphics.FromImage(image))
                    textHeight = (int)Math.Ceiling(measure.MeasureString(text, font, textWidth).Height);

                Bitmap output = new Bitmap(image.Width, image.Height + textHeight + (2 * margin));
                using (Graphics g = Graphics.FromImage(output))
                {
                    g.FillRectangle(Brushes.White, new Rectangle(Point.Empty, output.Size));
                    g.DrawImage(image, new Rectangle(Point.Empty, image.Size));
                    g.DrawLine(Pens.LightGray, margin, image.Height, image.Width - margin, image.Height);
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    g.DrawString(text, font, Brushes.Black, new RectangleF(margin, image.Height + margin, textWidth, textHeight + margin));
                }
                return output;
            }
        }
    }
}
