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
        ///
        /// <para>The value is used when no reticle is selected or when the selected reticle does not define its own
        /// click value, see [clink=BallisticCalculator.Reticle.Data.ReticleDefinition.VerticalClick]ReticleDefinition.VerticalClick[/clink].</para>
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [BXmlProperty("vertical-click", Optional = true)]
        public Measurement<AngularUnit>? VerticalClick { get; set; }

        /// <summary>
        /// Horizontal adjustment per one click
        ///
        /// <para>The value is used when no reticle is selected or when the selected reticle does not define its own
        /// click value, see [clink=BallisticCalculator.Reticle.Data.ReticleDefinition.HorizontalClick]ReticleDefinition.HorizontalClick[/clink].</para>
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [BXmlProperty("horizontal-click", Optional = true)]
        public Measurement<AngularUnit>? HorizontalClick { get; set; }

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

