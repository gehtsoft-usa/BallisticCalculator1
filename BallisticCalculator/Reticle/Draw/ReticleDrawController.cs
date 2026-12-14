using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using BallisticCalculator.Reticle.Data;
using Gehtsoft.Measurements;

namespace BallisticCalculator.Reticle.Draw
{
    /// <summary>
    /// The controller to draw a reticle on a canvas.
    /// </summary>
    public class ReticleDrawController
    {
        private readonly CoordinateTranslator mTranslator;
        private readonly ReticleDefinition mReticle;
        private readonly IReticleCanvas mCanvas;
        private const string BLACK = "black";

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="reticle">The reticle</param>
        /// <param name="canvas">The canvas</param>
        public ReticleDrawController(ReticleDefinition reticle, IReticleCanvas canvas)
        {
            mReticle = reticle;
            mCanvas = canvas;
            mTranslator = new CoordinateTranslator(reticle.Size.X, reticle.Size.Y, reticle.Zero.X, reticle.Zero.Y, canvas.Width, canvas.Height);
        }

        /// <summary>
        /// <para>Draw individual element.</para>
        /// <para>The method may be used to implement additional visualization.</para>
        /// </summary>
        /// <param name="element"></param>
        public void DrawElement(ReticleElement element)
        {
            switch (element)
            {
                case ReticleLine line:
                    {
                        mTranslator.Transform(line.Start.X, line.Start.Y, out float x0, out float y0);
                        mTranslator.Transform(line.End.X, line.End.Y, out float x1, out float y1);
                        mCanvas.Line(x0, y0, x1, y1, mTranslator.TransformL(line.LineWidth), line.Color ?? BLACK, line.LineStyle ?? ReticleLineStyle.Solid);
                    }
                    break;
                case ReticleCircle circle:
                    {
                        mTranslator.Transform(circle.Center.X, circle.Center.Y, out float x0, out float y0);
                        mCanvas.Circle(x0, y0, mTranslator.TransformL(circle.Radius), mTranslator.TransformL(circle.LineWidth), circle.Fill ?? false, circle.Color ?? BLACK, circle.LineStyle ?? ReticleLineStyle.Solid);
                    }
                    break;
                case ReticleRectangle rectangle:
                    {
                        mTranslator.Transform(rectangle.TopLeft.X, rectangle.TopLeft.Y, out float x0, out float y0);
                        float x1 = mTranslator.TransformL(rectangle.Size.X);
                        float y1 = mTranslator.TransformL(rectangle.Size.Y);
                        mCanvas.Rectangle(x0, y0, x0 + x1, y0 + y1, mTranslator.TransformL(rectangle.LineWidth), rectangle.Fill ?? false, rectangle.Color ?? BLACK, rectangle.LineStyle ?? ReticleLineStyle.Solid);
                    }
                    break;
                case ReticleText text:
                    {
                        mTranslator.Transform(text.Position.X, text.Position.Y, out float x0, out float y0);
                        var h = mTranslator.TransformL(text.TextHeight);
                        mCanvas.Text(x0, y0, h, text.Text, text.Color, text.Anchor ?? TextAnchor.Left);
                    }
                    break;
                case ReticlePath path:
                    DrawPath(path);
                    break;
            }
        }

        private void DrawPath(ReticlePath path)
        {
            using var canvasPath = mCanvas.CreatePath();
            foreach (var pathElement in path.Elements)
            {
                switch (pathElement)
                {
                    case ReticlePathElementMoveTo moveTo:
                        {
                            mTranslator.Transform(moveTo.Position.X, moveTo.Position.Y, out float x, out float y);
                            canvasPath.MoveTo(x, y);
                        }
                        break;
                    case ReticlePathElementLineTo lineTo:
                        {
                            mTranslator.Transform(lineTo.Position.X, lineTo.Position.Y, out float x, out float y);
                            canvasPath.LineTo(x, y);
                        }
                        break;
                    case ReticlePathElementArc arc:
                        {
                            mTranslator.Transform(arc.Position.X, arc.Position.Y, out float x, out float y);
                            canvasPath.Arc(mTranslator.TransformL(arc.Radius), x, y, arc.MajorArc, arc.ClockwiseDirection);
                        }
                        break;
                }
            }
            if (path.Fill ?? false)
                canvasPath.Close();
            mCanvas.Path(canvasPath, mTranslator.TransformL(path.LineWidth), path.Fill ?? false, path.Color ?? BLACK, path.LineStyle ?? ReticleLineStyle.Solid);
        }

        /// <summary>
        /// Draws the reticle on the specified canvas
        /// </summary>
        public void DrawReticle()
        {
            foreach (var element in mReticle.Elements)
                DrawElement(element);
        }

        private static IEnumerable<ReticleElement> CalculateBdc(ReticleDefinition reticle, IEnumerable<TrajectoryPoint> trajectory, Measurement<DistanceUnit> zero, bool closeBdc, DistanceUnit distanceUnits, string color)
        {
            // the rounded ranges at which the trajectory crosses each BDC point, in trajectory order
            var crossings = new List<double>[reticle.BulletDropCompensator.Count];
            for (int i = 0; i < crossings.Length; i++)
                crossings[i] = new List<double>();

            TrajectoryPoint previousPoint = null;
            foreach (var point in trajectory)
            {
                // the muzzle point has no angular drop (it is reported as 0 for a zero distance),
                // so pairing it with the next point fakes a crossing of every point below the centre
                if (point.Distance.Value <= 0)
                    continue;
                if (!closeBdc && point.Distance < zero)
                {
                    previousPoint = point;
                    continue;
                }
                if (closeBdc && point.Distance >= zero)
                    break;
                if (previousPoint == null)
                {
                    // the first point only seeds the crossing test; without this a near BDC
                    // (which never takes the skip branch above) would never get a previous point
                    previousPoint = point;
                    continue;
                }

                for (int i = 0; i < reticle.BulletDropCompensator.Count; i++)
                {
                    if (!BdcPointReached(previousPoint, point, reticle.BulletDropCompensator[i]))
                        continue;
                    var distance = Math.Round(point.Distance.In(distanceUnits));
                    if (!crossings[i].Contains(distance))
                        crossings[i].Add(distance);
                }
                previousPoint = point;
            }

            // a point the trajectory crosses more than once (e.g. an upper dot in a near BDC, passed
            // once on the way up and once on the way down) gets one label with all ranges: "60/170"
            for (int i = 0; i < reticle.BulletDropCompensator.Count; i++)
            {
                if (crossings[i].Count == 0)
                    continue;

                var bdcPoint = reticle.BulletDropCompensator[i];
                var x = bdcPoint.Position.X + bdcPoint.TextOffset;
                var y = bdcPoint.Position.Y - bdcPoint.TextHeight / 2;

                yield return new ReticleText()
                {
                    Position = new ReticlePosition() { X = x, Y = y },
                    TextHeight = bdcPoint.TextHeight,
                    Text = string.Join("/", crossings[i]),
                    Color = color,
                };
            }
        }

        private static bool BdcPointReached(TrajectoryPoint previousPoint, TrajectoryPoint point, ReticleBulletDropCompensatorPoint bdcPoint)
            => (previousPoint.DropAdjustment >= bdcPoint.Position.Y && point.DropAdjustment <= bdcPoint.Position.Y) ||
               (previousPoint.DropAdjustment <= bdcPoint.Position.Y && point.DropAdjustment >= bdcPoint.Position.Y);



        /// <summary>
        /// <para>BDC on the specified canvas</para>
        /// <para>Call this method after drawing the reticle</para>
        /// <para>NOTE: BDC puts the distance at the next trajectory point after the trajectory crossed the BDC level. So, for acceptable precision, the trajectory step must be equal or less than 25 yards.</para>
        /// <para>When the trajectory crosses the same BDC level more than once (for example, a point above the centre in a near BDC with a long zero, passed once while the bullet climbs and once while it falls), the point gets one label with all the distances separated by a slash, in the trajectory order, e.g. 60/170.</para>
        /// </summary>
        /// <param name="trajectory">The trajectory to get the BDC parameters</param>
        /// <param name="zero">The Zero distance</param>
        /// <param name="closeBdc">The flag indicating whether BDC point should take distance closer than zero (`true`) or more far than zero (`false`)</param>
        /// <param name="units">The units of the distance for BDC labels</param>
        /// <param name="color">The text color for BDC labels</param>
        public void DrawBulletDropCompensator(IEnumerable<TrajectoryPoint> trajectory, Measurement<DistanceUnit> zero, bool closeBdc, DistanceUnit units, string color)
        {
            foreach (var bdc in CalculateBdc(mReticle, trajectory, zero, closeBdc, units, color))
                DrawElement(bdc);
        }

        /// <summary>
        /// <para>Draws a square target on the specified canvas</para>
        /// <para>Use this method before drawing the reticle</para>
        /// </summary>
        /// <param name="trajectory">The trajectory to get the BDC parameters</param>
        /// <param name="targetSize">The size of a side of a rectangular target</param>
        /// <param name="targetDistance">The distance to the target</param>
        /// <param name="color">The color of the target</param>
        public void DrawTarget(IEnumerable<TrajectoryPoint> trajectory,
                                Measurement<DistanceUnit> targetSize, Measurement<DistanceUnit> targetDistance,
                                string color)
        {
            var angularTargetSize = MeasurementMath.Atan(targetSize / targetDistance);
            var trajectoryPoint = FindByDistance(trajectory, targetDistance);
            if (trajectoryPoint != null)
            {
                // The windage must be negated but the drop must not: the reticle's X grows to the
                // right while TrajectoryPoint.Windage is positive to the LEFT, whereas the reticle's
                // Y and DropAdjustment both take positive as up. So a bullet drifting right (a
                // negative windage) belongs at a positive reticle X.
                var centerY = trajectoryPoint.DropAdjustment;
                var centerX = -trajectoryPoint.WindageAdjustment;
                var x0 = centerX - angularTargetSize / 2;
                var y0 = centerY + angularTargetSize / 2;

                DrawElement(new ReticleRectangle()
                    {
                        TopLeft = new ReticlePosition(x0, y0),
                        Size = new ReticlePosition(angularTargetSize, angularTargetSize),
                        Fill = false,
                        Color = color,
                    });
            }
        }

        private static TrajectoryPoint FindByDistance(IEnumerable<TrajectoryPoint> trajectory, Measurement<DistanceUnit> distance)
        {
            TrajectoryPoint previous = null;

            foreach (var point in trajectory)
            {
                if (point.Distance > distance)
                    return previous;
                previous = point;
            }
            return null;
        }
    }
}
