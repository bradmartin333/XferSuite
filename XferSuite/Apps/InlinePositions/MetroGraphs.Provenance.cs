using XferHelper;

namespace XferSuite.Apps.InlinePositions
{
    /// <summary>
    /// Where the window's numbers came from: the facts of each file read and the checks of the
    /// positions
    /// </summary>
    public partial class MetroGraphs
    {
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
            _Files = input.Files;
            _Filters = filters;
            _Raw = raw;
            _Checks = Provenance.check(raw);
            return input.Data;
        }
    }
}
