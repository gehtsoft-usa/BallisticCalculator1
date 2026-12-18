using Gehtsoft.Measurements;

namespace BallisticCalculator
{
    /// <summary>
    /// A turret setting: a mark of a custom scale plus a number of clicks
    ///
    /// <para>The result of [clink=BallisticCalculator.TurretScale.ToSetting]TurretScale.ToSetting[/clink].</para>
    /// </summary>
    public class TurretSetting
    {
        /// <summary>
        /// The mark of the custom scale to set the turret to
        /// </summary>
        public TurretMark Mark { get; }

        /// <summary>
        /// The number of clicks to add to the mark
        ///
        /// <para>Positive clicks add to the adjustment of the mark, negative clicks reduce it. The value is
        /// 0 when no click value is known.</para>
        /// </summary>
        public int Clicks { get; }

        /// <summary>
        /// The adjustment the setting actually gives, relative to the zeroing setting
        /// </summary>
        public Measurement<AngularUnit> Adjustment { get; }

        /// <summary>
        /// The part of the requested adjustment the setting cannot give (requested minus actual)
        /// </summary>
        public Measurement<AngularUnit> Remainder { get; }

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="mark"></param>
        /// <param name="clicks"></param>
        /// <param name="adjustment"></param>
        /// <param name="remainder"></param>
        public TurretSetting(TurretMark mark, int clicks, Measurement<AngularUnit> adjustment, Measurement<AngularUnit> remainder)
        {
            Mark = mark;
            Clicks = clicks;
            Adjustment = adjustment;
            Remainder = remainder;
        }
    }
}
