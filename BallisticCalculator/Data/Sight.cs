using BallisticCalculator.Serialization;
using Gehtsoft.Measurements;
using System.Text.Json.Serialization;

namespace BallisticCalculator
{
    /// <summary>
    /// Sight/scope specification
    /// </summary>
    [BXmlElement("sight")]
    public class Sight
    {
        /// <summary>
        /// Height of the sight/scope over the bore axis
        /// </summary>
        [BXmlProperty("sight-height")]
        public Measurement<DistanceUnit> SightHeight { get; set; }

        /// <summary>
        /// Vertical adjustment per one click
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [BXmlProperty("vertical-click", Optional = true)]
        public Measurement<AngularUnit>? VerticalClick { get; set; }

        /// <summary>
        /// Horizontal adjustment per one click
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [BXmlProperty("horizontal-click", Optional = true)]
        public Measurement<AngularUnit>? HorizontalClick { get; set; }

        /// <summary>
        /// Custom scale of the vertical turret
        ///
        /// <para>The scale works together with [c]VerticalClick[/c]: the adjustment is the adjustment of the mark
        /// plus the clicks. The value is optional and is null when the turret has only regular clicks.</para>
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [BXmlProperty(Name = "vertical-scale", ChildElement = true, Optional = true)]
        public TurretScale VerticalScale { get; set; }

        /// <summary>
        /// Custom scale of the horizontal turret
        ///
        /// <para>The scale works together with [c]HorizontalClick[/c]: the adjustment is the adjustment of the mark
        /// plus the clicks. The value is optional and is null when the turret has only regular clicks.</para>
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [BXmlProperty(Name = "horizontal-scale", ChildElement = true, Optional = true)]
        public TurretScale HorizontalScale { get; set; }

        /// <summary>
        /// Default constructor
        /// </summary>
        public Sight()
        {
        }

        /// <summary>
        /// Parameterized constructor
        /// </summary>
        /// <param name="sightHeight"></param>
        /// <param name="verticalClick"></param>
        /// <param name="horizontalClick"></param>
        // not a [JsonConstructor]: its click parameters are not nullable while the properties are, which
        // System.Text.Json refuses to bind; JSON goes through the default constructor and the setters instead
        public Sight(Measurement<DistanceUnit> sightHeight, Measurement<AngularUnit> verticalClick, Measurement<AngularUnit> horizontalClick)
        {
            SightHeight = sightHeight;
            VerticalClick = verticalClick;
            HorizontalClick = horizontalClick;
        }
    }
}

