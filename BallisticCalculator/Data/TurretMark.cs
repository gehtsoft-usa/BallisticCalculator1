using BallisticCalculator.Serialization;
using Gehtsoft.Measurements;
using System.Text.Json.Serialization;

namespace BallisticCalculator
{
    /// <summary>
    /// One mark of a custom turret scale
    ///
    /// <para>A custom turret is marked with labels instead of (or in addition to) evenly spaced clicks, e.g. a PSO-1
    /// elevation turret is marked 1 to 10 for 100 to 1000 meters. Each mark carries the label printed on the turret
    /// and the adjustment angle it corresponds to.</para>
    /// </summary>
    [BXmlElement("turret-mark")]
    public class TurretMark
    {
        /// <summary>
        /// The label of the mark as printed on the turret, e.g. "3" or "300"
        /// </summary>
        [BXmlProperty("name")]
        public string Name { get; set; }

        /// <summary>
        /// The adjustment angle of the mark
        ///
        /// <para>The angle is measured from the same origin for all marks of a scale, e.g. as given in the
        /// manufacturer's table. The adjustment of a mark relative to the zeroing setting is calculated by the scale,
        /// see [clink=BallisticCalculator.TurretScale.ZeroMark]TurretScale.ZeroMark[/clink].</para>
        /// </summary>
        [BXmlProperty("angle")]
        public Measurement<AngularUnit> Angle { get; set; }

        /// <summary>
        /// Default constructor
        /// </summary>
        public TurretMark()
        {
        }

        /// <summary>
        /// Parameterized constructor
        /// </summary>
        /// <param name="name"></param>
        /// <param name="angle"></param>
        [JsonConstructor]
        public TurretMark(string name, Measurement<AngularUnit> angle)
        {
            Name = name;
            Angle = angle;
        }

        /// <summary>
        /// Creates a copy of the mark
        /// </summary>
        /// <returns></returns>
        public TurretMark Clone() => new TurretMark(Name, Angle);
    }
}
