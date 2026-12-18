using BallisticCalculator.Reticle.Data;
using BallisticCalculator.Test.Data.Serialization;
using AwesomeAssertions;
using Gehtsoft.Measurements;
using Xunit;

namespace BallisticCalculator.Test.Reticle
{
    /// <summary>
    /// Covers the optional description, zeroing data and turret data of a reticle: sight height, zero distance,
    /// ammunition, rifling, click values and custom turret scales. Each of them may be absent, and absent must
    /// stay null.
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
            reticle.VerticalClick = AngularUnit.MRad.New(0.1);
            reticle.HorizontalClick = AngularUnit.MRad.New(0.05);
            reticle.VerticalScale = CreateScale();
            reticle.HorizontalScale = new TurretScale(null, null, new[] { new TurretMark("L1", AngularUnit.MRad.New(1)) });
            return reticle;
        }

        // synthetic, uneven angles from the mechanical origin of the turret; zeroed on "3"
        private static TurretScale CreateScale() => new TurretScale("Range drum", "3", new[]
        {
            new TurretMark("1", AngularUnit.MRad.New(0)),
            new TurretMark("2", AngularUnit.MRad.New(0.9)),
            new TurretMark("3", AngularUnit.MRad.New(2.0)),
            new TurretMark("4", AngularUnit.MRad.New(3.4)),
        });

        private static void ShouldHaveNoTurretData(ReticleDefinition reticle)
        {
            reticle.VerticalClick.Should().BeNull();
            reticle.HorizontalClick.Should().BeNull();
            reticle.VerticalScale.Should().BeNull();
            reticle.HorizontalScale.Should().BeNull();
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
            ShouldHaveNoTurretData(reticle);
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
            xml.GetAttribute("vertical-click").Should().NotBeEmpty();
            xml.GetAttribute("horizontal-click").Should().NotBeEmpty();
            xml["vertical-scale"].Should().NotBeNull();
            xml["horizontal-scale"].Should().NotBeNull();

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

            reticle.VerticalClick.Should().Be(AngularUnit.MRad.New(0.1));
            reticle.HorizontalClick.Should().Be(AngularUnit.MRad.New(0.05));
            reticle.VerticalScale.Should().BeEquivalentTo(CreateScale());
            reticle.HorizontalScale.Name.Should().BeNull();
            reticle.HorizontalScale.ZeroMark.Should().BeNull();
            reticle.HorizontalScale.Marks.Should().HaveCount(1);
            reticle.HorizontalScale.Marks[0].Name.Should().Be("L1");
            reticle.HorizontalScale.Marks[0].Angle.Should().Be(AngularUnit.MRad.New(1));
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
            xml.HasAttribute("vertical-click").Should().BeFalse();
            xml.HasAttribute("horizontal-click").Should().BeFalse();
            xml["vertical-scale"].Should().BeNull();
            xml["horizontal-scale"].Should().BeNull();

            var reticle = serializer.Deserialize<ReticleDefinition>(xml);
            reticle.Description.Should().BeNull();
            reticle.SightHeight.Should().BeNull();
            reticle.ZeroDistance.Should().BeNull();
            reticle.VerticalOffset.Should().BeNull();
            reticle.Ammunition.Should().BeNull();
            reticle.Rifling.Should().BeNull();
            ShouldHaveNoTurretData(reticle);
        }

        [Fact]
        public void Read_HandWrittenFile()
        {
            // the form documented in the reticle-designer skill (references/file-format.md)
            const string text =
                "<reticle name=\"T\" size-x=\"12mrad\" size-y=\"12mrad\" zero-x=\"6mrad\" zero-y=\"6mrad\" " +
                "         description=\"d\" sight-height=\"5.5cm\" zero-distance=\"100m\" vertical-offset=\"-2in\"" +
                "         vertical-click=\"0.1mrad\" horizontal-click=\"0.25moa\">" +
                "  <ammunition bullet-weight=\"9.8g\" ballistic-coefficient=\"0.187G7\" muzzle-velocity=\"830m/s\" " +
                "              bullet-diameter=\"7.92mm\" bullet-length=\"35.3mm\" />" +
                "  <rifling rifling-step=\"240mm\" direction=\"Right\" />" +
                "  <vertical-scale name=\"PSO\" zero-mark=\"1\">" +
                "    <marks>" +
                "      <turret-mark name=\"1\" angle=\"0mrad\" />" +
                "      <turret-mark name=\"2\" angle=\"1.2mrad\" />" +
                "    </marks>" +
                "  </vertical-scale>" +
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
            reticle.VerticalClick.Should().Be(AngularUnit.MRad.New(0.1));
            reticle.HorizontalClick.Should().Be(AngularUnit.MOA.New(0.25));
            reticle.VerticalScale.Name.Should().Be("PSO");
            reticle.VerticalScale.ZeroMark.Should().Be("1");
            reticle.VerticalScale.Marks.Should().HaveCount(2);
            reticle.VerticalScale.ToAdjustment("2").Should().Be(AngularUnit.MRad.New(1.2));
            reticle.HorizontalScale.Should().BeNull();
        }

        [Fact]
        public void RoundTrip_PartiallySet()
        {
            var original = CreateReticle();
            original.ZeroDistance = DistanceUnit.Yard.New(300);
            original.Rifling = new Rifling(DistanceUnit.Inch.New(10), TwistDirection.Left);
            original.VerticalClick = AngularUnit.MOA.New(0.25);

            var serializer = new SerializerRoundtrip();
            var reticle = serializer.Deserialize<ReticleDefinition>(serializer.Serialize(original));

            reticle.ZeroDistance.Should().Be(DistanceUnit.Yard.New(300));
            reticle.Rifling.RiflingStep.Should().Be(DistanceUnit.Inch.New(10));
            reticle.Rifling.Direction.Should().Be(TwistDirection.Left);
            reticle.Description.Should().BeNull();
            reticle.SightHeight.Should().BeNull();
            reticle.Ammunition.Should().BeNull();
            reticle.VerticalOffset.Should().BeNull();
            reticle.VerticalClick.Should().Be(AngularUnit.MOA.New(0.25));
            reticle.HorizontalClick.Should().BeNull();
            reticle.VerticalScale.Should().BeNull();
            reticle.HorizontalScale.Should().BeNull();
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

            copy.VerticalClick.Should().Be(original.VerticalClick);
            copy.HorizontalClick.Should().Be(original.HorizontalClick);
            copy.VerticalScale.Should().NotBeSameAs(original.VerticalScale);
            copy.VerticalScale.Should().BeEquivalentTo(original.VerticalScale);
            copy.VerticalScale.Marks[0].Should().NotBeSameAs(original.VerticalScale.Marks[0]);
            copy.HorizontalScale.Should().NotBeSameAs(original.HorizontalScale);
            copy.HorizontalScale.Should().BeEquivalentTo(original.HorizontalScale);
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
            ShouldHaveNoTurretData(copy);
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
