using BallisticCalculator.Serialization;
using Gehtsoft.Measurements;
using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace BallisticCalculator
{
    /// <summary>
    /// A custom turret scale: a list of labeled marks, each with its adjustment angle
    ///
    /// <para>A scale belongs to the scope and is kept in the reticle definition
    /// ([clink=BallisticCalculator.Reticle.Data.ReticleDefinition.VerticalScale]ReticleDefinition.VerticalScale[/clink] or
    /// [clink=BallisticCalculator.Reticle.Data.ReticleDefinition.HorizontalScale]ReticleDefinition.HorizontalScale[/clink]).</para>
    /// <para>A custom scale works together with the regular clicks: the adjustment of a setting is the adjustment
    /// of the mark plus the number of clicks multiplied by the click value. The click value is the one of the
    /// reticle ([clink=BallisticCalculator.Reticle.Data.ReticleDefinition.VerticalClick]ReticleDefinition.VerticalClick[/clink] or
    /// [clink=BallisticCalculator.Reticle.Data.ReticleDefinition.HorizontalClick]ReticleDefinition.HorizontalClick[/clink]),
    /// or of the sight ([clink=BallisticCalculator.Sight.VerticalClick]Sight.VerticalClick[/clink] or
    /// [clink=BallisticCalculator.Sight.HorizontalClick]Sight.HorizontalClick[/clink]) when the reticle does not
    /// set it. The scale does not pick the click value itself, it is passed to each call. There is no
    /// interpolation between the marks.</para>
    /// <para>All adjustments are relative to the zeroing setting, i.e. to the mark the turret is set to when the
    /// weapon is zeroed ([clink=BallisticCalculator.TurretScale.ZeroMark]ZeroMark[/clink]). The resulting angle is what
    /// goes into [clink=BallisticCalculator.ShotParameters.ShotDropAdjustment]ShotParameters.ShotDropAdjustment[/clink]
    /// or [clink=BallisticCalculator.ShotParameters.ShotWindageAdjustment]ShotParameters.ShotWindageAdjustment[/clink].</para>
    /// </summary>
    [BXmlElement("turret-scale")]
    public class TurretScale
    {
        /// <summary>
        /// The name of the scale
        ///
        /// <para>The value is optional and is null when it is not set.</para>
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [BXmlProperty("name", Optional = true)]
        public string Name { get; set; }

        /// <summary>
        /// The name of the mark the turret is set to when the weapon is zeroed
        ///
        /// <para>The adjustment of every mark is its angle minus the angle of this mark. When the value is null,
        /// the angles of the marks are taken as adjustments relative to the zeroing setting as they are.</para>
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [BXmlProperty("zero-mark", Optional = true)]
        public string ZeroMark { get; set; }

        /// <summary>
        /// The marks of the scale
        /// </summary>
        [BXmlProperty("marks", Collection = true)]
        public List<TurretMark> Marks { get; set; } = new List<TurretMark>();

        /// <summary>
        /// Default constructor
        /// </summary>
        public TurretScale()
        {
        }

        /// <summary>
        /// Parameterized constructor
        /// </summary>
        /// <param name="name"></param>
        /// <param name="zeroMark"></param>
        /// <param name="marks"></param>
        public TurretScale(string name, string zeroMark, IEnumerable<TurretMark> marks)
        {
            Name = name;
            ZeroMark = zeroMark;
            if (marks != null)
                Marks.AddRange(marks);
        }

        /// <summary>
        /// Finds a mark by its name
        /// </summary>
        /// <param name="name"></param>
        /// <returns>The mark or null if there is no mark with such name</returns>
        public TurretMark Find(string name)
        {
            foreach (var mark in Marks)
                if (mark != null && mark.Name == name)
                    return mark;
            return null;
        }

        /// <summary>
        /// Returns the adjustment of the mark relative to the zeroing setting
        /// </summary>
        /// <param name="mark"></param>
        /// <returns>The adjustment in the unit of the mark's angle</returns>
        /// <exception cref="InvalidOperationException">The zero mark is set but the scale has no mark with that name</exception>
        public Measurement<AngularUnit> MarkAdjustment(TurretMark mark)
        {
            ArgumentNullException.ThrowIfNull(mark);
            var unit = mark.Angle.Unit;
            return new Measurement<AngularUnit>(mark.Angle.In(unit) - ZeroAngle().In(unit), unit);
        }

        /// <summary>
        /// Calculates the adjustment of a turret setting, relative to the zeroing setting
        /// </summary>
        /// <param name="mark">The mark the turret is set to</param>
        /// <param name="clicks">The number of clicks added to the mark</param>
        /// <param name="clickValue">The value of one click; may be null when [c]clicks[/c] is 0</param>
        /// <returns>The adjustment in the unit of the mark's angle</returns>
        /// <exception cref="ArgumentException">Clicks are not 0 but the click value is not set</exception>
        public Measurement<AngularUnit> ToAdjustment(TurretMark mark, int clicks = 0, Measurement<AngularUnit>? clickValue = null)
        {
            var adjustment = MarkAdjustment(mark);
            if (clicks == 0)
                return adjustment;
            if (clickValue == null)
                throw new ArgumentException("The click value must be set when the clicks are used", nameof(clickValue));
            var unit = adjustment.Unit;
            return new Measurement<AngularUnit>(adjustment.Value + clicks * clickValue.Value.In(unit), unit);
        }

        /// <summary>
        /// Calculates the adjustment of a turret setting, with the mark given by its name
        /// </summary>
        /// <param name="markName">The name of the mark the turret is set to</param>
        /// <param name="clicks">The number of clicks added to the mark</param>
        /// <param name="clickValue">The value of one click; may be null when [c]clicks[/c] is 0</param>
        /// <returns>The adjustment in the unit of the mark's angle</returns>
        /// <exception cref="ArgumentException">There is no mark with such name, or clicks are not 0 but the click value is not set</exception>
        public Measurement<AngularUnit> ToAdjustment(string markName, int clicks = 0, Measurement<AngularUnit>? clickValue = null)
        {
            var mark = Find(markName) ?? throw new ArgumentException($"The scale has no mark '{markName}'", nameof(markName));
            return ToAdjustment(mark, clicks, clickValue);
        }

        /// <summary>
        /// Finds the turret setting for the requested adjustment
        ///
        /// <para>The setting is the mark nearest to the requested adjustment plus the number of clicks, rounded to the
        /// nearest whole click, that covers the rest. The clicks may be negative. Without a click value only the
        /// nearest mark is chosen and the whole rest goes to
        /// [clink=BallisticCalculator.TurretSetting.Remainder]TurretSetting.Remainder[/clink].</para>
        /// </summary>
        /// <param name="adjustment">The requested adjustment relative to the zeroing setting, e.g. [c]TrajectoryPoint.DropAdjustment[/c] with the sign inverted</param>
        /// <param name="clickValue">The value of one click, or null if the turret has no clicks between the marks</param>
        /// <returns>The setting; its adjustment and remainder are in the unit of [c]adjustment[/c]</returns>
        /// <exception cref="InvalidOperationException">The scale has no marks, or the zero mark is not found</exception>
        public TurretSetting ToSetting(Measurement<AngularUnit> adjustment, Measurement<AngularUnit>? clickValue = null)
        {
            var unit = adjustment.Unit;
            double requested = adjustment.Value;
            double zero = ZeroAngle().In(unit);

            TurretMark best = null;
            double bestAdjustment = 0;
            foreach (var mark in Marks)
            {
                if (mark == null)
                    continue;
                double markAdjustment = mark.Angle.In(unit) - zero;
                if (best == null || Math.Abs(requested - markAdjustment) < Math.Abs(requested - bestAdjustment))
                {
                    best = mark;
                    bestAdjustment = markAdjustment;
                }
            }

            if (best == null)
                throw new InvalidOperationException("The scale has no marks");

            int clicks = 0;
            double actual = bestAdjustment;
            if (clickValue != null)
            {
                double click = Math.Abs(clickValue.Value.In(unit));
                if (click > 0)
                {
                    clicks = (int)Math.Round((requested - bestAdjustment) / click, MidpointRounding.AwayFromZero);
                    actual = bestAdjustment + clicks * click;
                }
            }

            return new TurretSetting(best, clicks,
                                     new Measurement<AngularUnit>(actual, unit),
                                     new Measurement<AngularUnit>(requested - actual, unit));
        }

        /// <summary>
        /// Creates a deep copy of the scale
        /// </summary>
        /// <returns></returns>
        public TurretScale Clone()
        {
            var copy = new TurretScale() { Name = Name, ZeroMark = ZeroMark };
            foreach (var mark in Marks)
                copy.Marks.Add(mark?.Clone());
            return copy;
        }

        private Measurement<AngularUnit> ZeroAngle()
        {
            if (ZeroMark == null)
                return Measurement<AngularUnit>.ZERO;
            var mark = Find(ZeroMark) ?? throw new InvalidOperationException($"The zero mark '{ZeroMark}' is not found in the scale");
            return mark.Angle;
        }
    }
}
