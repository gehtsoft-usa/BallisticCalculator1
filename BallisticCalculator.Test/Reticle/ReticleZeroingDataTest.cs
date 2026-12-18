using BallisticCalculator.Reticle.Data;
using BallisticCalculator.Test.Data.Serialization;
using AwesomeAssertions;
using Gehtsoft.Measurements;
using Xunit;

namespace BallisticCalculator.Test.Reticle
{
    /// <summary>
    /// Covers the optional description and zeroing data of a reticle: sight height, zero distance,
    /// ammunition and rifling. Each of them may be absent, and absent must stay null.
    /// </summary>
    public class ReticleZeroingDataTest
    {
        private static ReticleDefinition CreateReticle() => new ReticleDefinition()
        {
            Name = "Test Reticle",
            Size = new ReticlePosition(10, 10, AngularUnit.MRad),
            Zero = new ReticlePosition(5, 5, AngularUnit.MRad),
        };

        private static ReticleDefinition CreateZeroedReticle()
        {
            var reticle = CreateReticle();
            reticle.Description = "PSO-1 style rangefinding grid";
            reticle.SightHeight = DistanceUnit.Centimeter.New(5.5);
            reticle.ZeroDistance = DistanceUnit.Meter.New(100);
            reticle.VerticalOffset = DistanceUnit.Centimeter.New(10);
            reticle.Ammunition = new Ammunition(WeightUnit.Gram.New(9.8),
                                                new BallisticCoefficient(0.187, DragTableId.G7),
                                                VelocityUnit.MetersPerSecond.New(830),
                                                DistanceUnit.Millimeter.New(7.92),
                                                DistanceUnit.Millimeter.New(35.3));
            reticle.Rifling = new Rifling(DistanceUnit.Millimeter.New(240), TwistDirection.Right);
            return reticle;
        }

        [Fact]
        public void NewReticle_HasNoZeroingData()
        {
            var reticle = new ReticleDefinition();
            reticle.Description.Should().BeNull();
            reticle.SightHeight.Should().BeNull();
            reticle.ZeroDistance.Should().BeNull();
            reticle.VerticalOffset.Should().BeNull();
            reticle.Ammunition.Should().BeNull();
            reticle.Rifling.Should().BeNull();
        }

        [Fact]
        public void RoundTrip_AllSet()
        {
            var serializer = new SerializerRoundtrip();
            var xml = serializer.Serialize(CreateZeroedReticle());

            xml.GetAttribute("description").Should().Be("PSO-1 style rangefinding grid");
            xml.GetAttribute("sight-height").Should().NotBeEmpty();
            xml.GetAttribute("zero-distance").Should().NotBeEmpty();
            xml.GetAttribute("vertical-offset").Should().NotBeEmpty();
            xml["ammunition"].Should().NotBeNull();
            xml["rifling"].Should().NotBeNull();

            var reticle = serializer.Deserialize<ReticleDefinition>(xml);

            reticle.Description.Should().Be("PSO-1 style rangefinding grid");
            reticle.SightHeight.Should().Be(DistanceUnit.Centimeter.New(5.5));
            reticle.ZeroDistance.Should().Be(DistanceUnit.Meter.New(100));
            reticle.VerticalOffset.Should().Be(DistanceUnit.Centimeter.New(10));

            reticle.Ammunition.Should().NotBeNull();
            reticle.Ammunition.Weight.Should().Be(WeightUnit.Gram.New(9.8));
            reticle.Ammunition.BallisticCoefficient.Value.Should().Be(0.187);
            reticle.Ammunition.BallisticCoefficient.Table.Should().Be(DragTableId.G7);
            reticle.Ammunition.MuzzleVelocity.Should().Be(VelocityUnit.MetersPerSecond.New(830));
            reticle.Ammunition.BulletDiameter.Should().Be(DistanceUnit.Millimeter.New(7.92));
            reticle.Ammunition.BulletLength.Should().Be(DistanceUnit.Millimeter.New(35.3));

            reticle.Rifling.Should().NotBeNull();
            reticle.Rifling.RiflingStep.Should().Be(DistanceUnit.Millimeter.New(240));
            reticle.Rifling.Direction.Should().Be(TwistDirection.Right);
        }

        [Fact]
        public void RoundTrip_NoneSet_StaysNullAndWritesNothing()
        {
            var serializer = new SerializerRoundtrip();
            var xml = serializer.Serialize(CreateReticle());

            xml.HasAttribute("description").Should().BeFalse();
            xml.HasAttribute("sight-height").Should().BeFalse();
            xml.HasAttribute("zero-distance").Should().BeFalse();
            xml.HasAttribute("vertical-offset").Should().BeFalse();
            xml["ammunition"].Should().BeNull();
            xml["rifling"].Should().BeNull();

            var reticle = serializer.Deserialize<ReticleDefinition>(xml);
            reticle.Description.Should().BeNull();
            reticle.SightHeight.Should().BeNull();
            reticle.ZeroDistance.Should().BeNull();
            reticle.VerticalOffset.Should().BeNull();
            reticle.Ammunition.Should().BeNull();
            reticle.Rifling.Should().BeNull();
        }

        [Fact]
        public void Read_HandWrittenFile()
        {
            // the form documented in the reticle-designer skill (references/file-format.md)
            const string text =
                "<reticle name=\"T\" size-x=\"12mrad\" size-y=\"12mrad\" zero-x=\"6mrad\" zero-y=\"6mrad\" " +
                "         description=\"d\" sight-height=\"5.5cm\" zero-distance=\"100m\" vertical-offset=\"-2in\">" +
                "  <ammunition bullet-weight=\"9.8g\" ballistic-coefficient=\"0.187G7\" muzzle-velocity=\"830m/s\" " +
                "              bullet-diameter=\"7.92mm\" bullet-length=\"35.3mm\" />" +
                "  <rifling rifling-step=\"240mm\" direction=\"Right\" />" +
                "  <elements />" +
                "</reticle>";
            var document = new System.Xml.XmlDocument();
            document.LoadXml(text);
            var reticle = new BallisticCalculator.Serialization.BallisticXmlDeserializer()
                .Deserialize(document.DocumentElement, typeof(ReticleDefinition)) as ReticleDefinition;

            reticle.Description.Should().Be("d");
            reticle.SightHeight.Should().Be(DistanceUnit.Centimeter.New(5.5));
            reticle.ZeroDistance.Should().Be(DistanceUnit.Meter.New(100));
            reticle.VerticalOffset.Should().Be(DistanceUnit.Inch.New(-2));
            reticle.Ammunition.Weight.Should().Be(WeightUnit.Gram.New(9.8));
            reticle.Ammunition.BallisticCoefficient.Should().Be(new BallisticCoefficient(0.187, DragTableId.G7));
            reticle.Ammunition.MuzzleVelocity.Should().Be(VelocityUnit.MetersPerSecond.New(830));
            reticle.Ammunition.BulletDiameter.Should().Be(DistanceUnit.Millimeter.New(7.92));
            reticle.Ammunition.BulletLength.Should().Be(DistanceUnit.Millimeter.New(35.3));
            reticle.Rifling.RiflingStep.Should().Be(DistanceUnit.Millimeter.New(240));
            reticle.Rifling.Direction.Should().Be(TwistDirection.Right);
        }

        [Fact]
        public void RoundTrip_PartiallySet()
        {
            var original = CreateReticle();
            original.ZeroDistance = DistanceUnit.Yard.New(300);
            original.Rifling = new Rifling(DistanceUnit.Inch.New(10), TwistDirection.Left);

            var serializer = new SerializerRoundtrip();
            var reticle = serializer.Deserialize<ReticleDefinition>(serializer.Serialize(original));

            reticle.ZeroDistance.Should().Be(DistanceUnit.Yard.New(300));
            reticle.Rifling.RiflingStep.Should().Be(DistanceUnit.Inch.New(10));
            reticle.Rifling.Direction.Should().Be(TwistDirection.Left);
            reticle.Description.Should().BeNull();
            reticle.SightHeight.Should().BeNull();
            reticle.Ammunition.Should().BeNull();
            reticle.VerticalOffset.Should().BeNull();
        }

        [Fact]
        public void Clone_CopiesZeroingDataDeeply()
        {
            var original = CreateZeroedReticle();
            original.Ammunition.CustomTableFileName = "custom.drg";

            var copy = original.Clone();

            copy.Description.Should().Be(original.Description);
            copy.SightHeight.Should().Be(original.SightHeight);
            copy.ZeroDistance.Should().Be(original.ZeroDistance);
            copy.VerticalOffset.Should().Be(original.VerticalOffset);

            copy.Ammunition.Should().NotBeSameAs(original.Ammunition);
            copy.Ammunition.Should().BeEquivalentTo(original.Ammunition);

            copy.Rifling.Should().NotBeSameAs(original.Rifling);
            copy.Rifling.Should().BeEquivalentTo(original.Rifling);
        }

        [Fact]
        public void Clone_NoZeroingData()
        {
            var copy = CreateReticle().Clone();
            copy.Description.Should().BeNull();
            copy.SightHeight.Should().BeNull();
            copy.ZeroDistance.Should().BeNull();
            copy.VerticalOffset.Should().BeNull();
            copy.Ammunition.Should().BeNull();
            copy.Rifling.Should().BeNull();
        }

        [Fact]
        public void Clone_WithoutSizeAndZero()
        {
            var copy = new ReticleDefinition() { Name = "Empty" }.Clone();
            copy.Name.Should().Be("Empty");
            copy.Size.Should().BeNull();
            copy.Zero.Should().BeNull();
        }
    }
}
