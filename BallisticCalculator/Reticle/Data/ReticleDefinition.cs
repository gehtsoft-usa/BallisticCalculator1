using BallisticCalculator.Serialization;
using Gehtsoft.Measurements;
using System;
using System.Collections.Generic;
using System.Text;

namespace BallisticCalculator.Reticle.Data
{
    /// <summary>
    /// <para>The definition of a reticle</para>
    /// <para>A reticle is a set of graphical primitives drawn in the 2D space defined with coordinates
    /// with angular measurements. </para>
    /// <para>A reticle has size defined in angular measurements (field of vision), in most cases the field of vision
    /// is the same vertically and horizontally.</para>
    /// <para>A reticle also has a "zero" point, which is typically the point where the scope is zeroed to. It may or may be not a geometrical center of the reticle</para>
    /// <para>The X coordinate direction is left to right, e.g. negative offset is left of zero point, and positive offset is right of zero point</para>
    /// <para>The Y coordinate direction is bottom to top , e.g. negative offset is bottom of zero point, and positive offset is top of zero point</para>
    /// </summary>
    [BXmlElement("reticle")]
    public class ReticleDefinition : ICloneable
    {
        /// <summary>
        /// The name of the reticle
        /// </summary>
        [BXmlProperty(Name = "name")]
        public string Name { get; set; }

        /// <summary>
        /// The size of the reticle
        /// </summary>
        [BXmlProperty(Name = "size", ChildElement = true, FlattenChild = true)]
        public ReticlePosition Size { get; set; }

        /// <summary>
        /// <para>The position of the zero coordinate in the reticle</para>
        /// <para>If no position is set, the zero point is take as the center of the reticle</para>
        /// </summary>
        [BXmlProperty(Name = "zero", ChildElement = true, FlattenChild = true, Optional = true)]
        public ReticlePosition Zero { get; set; }

        /// <summary>
        /// The description of the reticle
        ///
        /// The value is optional and is null when it is not set.
        /// </summary>
        [BXmlProperty(Name = "description", Optional = true)]
        public string Description { get; set; }

        /// <summary>
        /// The sight height the reticle is zeroed with
        ///
        /// The value is informational: together with the zero distance, the ammunition and the rifling it
        /// tells for which setup the reticle (e.g. its bullet drop compensator) is made. The value is optional
        /// and is null when it is not set.
        /// </summary>
        [BXmlProperty(Name = "sight-height", Optional = true)]
        public Measurement<DistanceUnit>? SightHeight { get; set; }

        /// <summary>
        /// The distance the reticle is zeroed at
        ///
        /// The value is optional and is null when it is not set.
        /// </summary>
        [BXmlProperty(Name = "zero-distance", Optional = true)]
        public Measurement<DistanceUnit>? ZeroDistance { get; set; }

        /// <summary>
        /// The vertical offset of the zero impact point from the aim point
        ///
        /// Positive values are up, negative values are down, the same as [c]ZeroingParameters.VerticalOffset[/c].
        /// For example, a sight zeroed at 6 o'clock hits above the aim point. The value is optional and is null
        /// when it is not set.
        /// </summary>
        [BXmlProperty(Name = "vertical-offset", Optional = true)]
        public Measurement<DistanceUnit>? VerticalOffset { get; set; }

        /// <summary>
        /// The ammunition the reticle is zeroed with
        ///
        /// The value is optional and is null when it is not set.
        /// </summary>
        [BXmlProperty(ChildElement = true, Optional = true)]
        public Ammunition Ammunition { get; set; }

        /// <summary>
        /// The rifling (twist rate and direction) of the barrel the reticle is zeroed with
        ///
        /// The value is optional and is null when it is not set.
        /// </summary>
        [BXmlProperty(ChildElement = true, Optional = true)]
        public Rifling Rifling { get; set; }

        /// <summary>
        /// Vertical adjustment per one click of the standard turret of the scope
        ///
        /// <para>When the value is set, it is used instead of [clink=BallisticCalculator.Sight.VerticalClick]Sight.VerticalClick[/clink]
        /// while the reticle is selected; it is also the click value of [c]VerticalScale[/c]. The value is optional
        /// and is null when it is not set.</para>
        /// </summary>
        [BXmlProperty(Name = "vertical-click", Optional = true)]
        public Measurement<AngularUnit>? VerticalClick { get; set; }

        /// <summary>
        /// Horizontal adjustment per one click of the standard turret of the scope
        ///
        /// <para>When the value is set, it is used instead of [clink=BallisticCalculator.Sight.HorizontalClick]Sight.HorizontalClick[/clink]
        /// while the reticle is selected; it is also the click value of [c]HorizontalScale[/c]. The value is optional
        /// and is null when it is not set.</para>
        /// </summary>
        [BXmlProperty(Name = "horizontal-click", Optional = true)]
        public Measurement<AngularUnit>? HorizontalClick { get; set; }

        /// <summary>
        /// Custom scale of the vertical turret of the scope
        ///
        /// <para>The scale works together with the vertical click value: the adjustment is the adjustment of the mark
        /// plus the clicks. The value is optional and is null when the turret has only regular clicks.</para>
        /// </summary>
        [BXmlProperty(Name = "vertical-scale", ChildElement = true, Optional = true)]
        public TurretScale VerticalScale { get; set; }

        /// <summary>
        /// Custom scale of the horizontal turret of the scope
        ///
        /// <para>The scale works together with the horizontal click value: the adjustment is the adjustment of the
        /// mark plus the clicks. The value is optional and is null when the turret has only regular clicks.</para>
        /// </summary>
        [BXmlProperty(Name = "horizontal-scale", ChildElement = true, Optional = true)]
        public TurretScale HorizontalScale { get; set; }

        /// <summary>
        /// Collection of reticle elements
        /// </summary>
        [BXmlProperty(Name = "elements", Collection = true)]
        public ReticleElementsCollection Elements { get; } = new ReticleElementsCollection();

        /// <summary>
        /// Collection of a bullet drop compensation points
        /// </summary>
        [BXmlProperty(Name = "bdc", Collection = true, Optional = true)]
        public ReticleBulletDropCompensatorPointCollection BulletDropCompensator { get; } = new ReticleBulletDropCompensatorPointCollection();

        /// <summary>Creates a new object that is a copy of the current instance.</summary>
        /// <returns>A new object that is a copy of this instance.</returns>
        object ICloneable.Clone() => Clone();

        /// <summary>Creates a new object that is a copy of the current instance.</summary>
        /// <returns>A new object that is a copy of this instance.</returns>
        public ReticleDefinition Clone()
        {
            var copy = new ReticleDefinition()
            {
                Name = this.Name,
                Size = this.Size?.Clone(),
                Zero = this.Zero?.Clone(),
                Description = this.Description,
                SightHeight = this.SightHeight,
                ZeroDistance = this.ZeroDistance,
                VerticalOffset = this.VerticalOffset,
                Ammunition = this.Ammunition == null ? null : new Ammunition(this.Ammunition.Weight, this.Ammunition.BallisticCoefficient,
                                                                             this.Ammunition.MuzzleVelocity, this.Ammunition.BulletDiameter,
                                                                             this.Ammunition.BulletLength)
                {
                    CustomTableFileName = this.Ammunition.CustomTableFileName
                },
                Rifling = this.Rifling == null ? null : new Rifling(this.Rifling.RiflingStep, this.Rifling.Direction),
                VerticalClick = this.VerticalClick,
                HorizontalClick = this.HorizontalClick,
                VerticalScale = this.VerticalScale?.Clone(),
                HorizontalScale = this.HorizontalScale?.Clone(),
            };

            for (int i = 0; i < Elements.Count; i++)
                copy.Elements.Add(this.Elements[i].Clone());

            for (int i = 0; i < BulletDropCompensator.Count; i++)
                copy.BulletDropCompensator.Add(this.BulletDropCompensator[i].Clone());

            return copy;
        }
    }
}
