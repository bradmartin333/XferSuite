using OxyPlot;
using OxyPlot.Series;
using System;
using System.Collections.Generic;

namespace XferSuite.Apps.InlinePositions
{
    /// <summary>
    /// Many arrows, each with its own colour, as one series. One series for thousands of arrows
    /// renders and hit-tests far faster than one series per arrow. Arrows are drawn in the order
    /// they were added, and the tracker shows the text of the arrow under the mouse.
    /// </summary>
    internal class ArrowSeries : LineSeries
    {
        private const int PointsPerArrow = 6; // From, to, both barbs, back to the tip, NaN break
        private readonly List<OxyColor> _Colors = new List<OxyColor>();
        private readonly List<string> _Info = new List<string>();

        public void AddArrow(DataPoint from, DataPoint to, DataPoint barbA, DataPoint barbB, OxyColor color, string info)
        {
            Points.Add(from);
            Points.Add(to);
            Points.Add(barbA);
            Points.Add(barbB);
            Points.Add(to);
            Points.Add(DataPoint.Undefined); // Keeps hit-testing from joining neighbouring arrows
            _Colors.Add(color);
            _Info.Add(info);
        }

        public override void Render(IRenderContext rc)
        {
            List<ScreenPoint> arrow = new List<ScreenPoint>(PointsPerArrow - 1);
            List<ScreenPoint> buffer = new List<ScreenPoint>(PointsPerArrow - 1);
            double minDistSquared = MinimumSegmentLength * MinimumSegmentLength;
            using (rc.AutoResetClip(GetClippingRect()))
            {
                for (int i = 0; i < _Colors.Count; i++)
                {
                    arrow.Clear();
                    for (int j = 0; j < PointsPerArrow - 1; j++)
                    {
                        DataPoint p = Points[i * PointsPerArrow + j];
                        if (IsValidPoint(p)) arrow.Add(Transform(p));
                    }
                    if (arrow.Count < 2) continue;
                    buffer.Clear();
                    rc.DrawReducedLine(arrow, minDistSquared, _Colors[i], StrokeThickness, EdgeRenderingMode,
                        null, LineJoin, buffer, null);
                }
            }
        }

        public override TrackerHitResult GetNearestPoint(ScreenPoint point, bool interpolate)
        {
            TrackerHitResult result = base.GetNearestPoint(point, interpolate);
            if (result != null)
            {
                int arrow = (int)Math.Floor(result.Index) / PointsPerArrow;
                if (arrow >= 0 && arrow < _Info.Count)
                    result.Text += Environment.NewLine + _Info[arrow];
            }
            return result;
        }
    }

    /// <summary>
    /// Many circle markers, each with its own colour and size, as one series. Markers are drawn
    /// in the order they were added, and the tracker shows the text of the marker under the mouse.
    /// </summary>
    internal class MarkerSeries : ScatterSeries
    {
        private readonly List<OxyColor> _Fills = new List<OxyColor>();
        private readonly List<string> _Info = new List<string>();

        public MarkerSeries()
        {
            MarkerType = MarkerType.Circle;
        }

        public void AddMarker(double x, double y, double size, OxyColor fill, string info)
        {
            Points.Add(new ScatterPoint(x, y, size));
            _Fills.Add(fill);
            _Info.Add(info);
        }

        public override void Render(IRenderContext rc)
        {
            using (rc.AutoResetClip(GetClippingRect()))
            {
                for (int i = 0; i < Points.Count; i++)
                {
                    ScatterPoint p = Points[i];
                    // A NaN angle error has no size to draw
                    if (!IsValidPoint(p.X, p.Y) || double.IsNaN(p.Size) || p.Size <= 0) continue;
                    rc.DrawMarker(Transform(new DataPoint(p.X, p.Y)), MarkerType, null, p.Size,
                        _Fills[i], MarkerStroke, MarkerStrokeThickness, EdgeRenderingMode);
                }
            }
        }

        public override TrackerHitResult GetNearestPoint(ScreenPoint point, bool interpolate)
        {
            TrackerHitResult result = base.GetNearestPoint(point, interpolate);
            if (result != null)
            {
                int index = (int)Math.Round(result.Index);
                if (index >= 0 && index < _Info.Count)
                    result.Text += Environment.NewLine + _Info[index];
            }
            return result;
        }
    }
}