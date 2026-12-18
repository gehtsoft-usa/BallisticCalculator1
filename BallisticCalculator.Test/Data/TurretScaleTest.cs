using System;
using System.Text.Json;
using AwesomeAssertions;
using BallisticCalculator.Test.Data.Serialization;
using Gehtsoft.Measurements;
using Xunit;

namespace BallisticCalculator.Test.Data
{
    /// <summary>
    /// Custom turret scales: labeled marks with angles, combined with the regular clicks of the sight.
    /// The angles are synthetic (not a real PSO-1 table); they only need to be uneven.
    /// </summary>
    public class TurretScaleTest
    {
        // marks measured from the mechanical origin of the turret, as a manufacturer's table would give them;
        // the weapon is zeroed with the turret on "3"
        private static TurretScale CreateScale() => new TurretScale("Range drum", "3", new[]
        {
            new TurretMark("1", AngularUnit.MRad.New(0)),
            new TurretMark("2", AngularUnit.MRad.New(0.9)),
            new TurretMark("3", AngularUnit.MRad.New(2.0)),
            new TurretMark("4", AngularUnit.MRad.New(3.4)),
            new TurretMark("5", AngularUnit.MRad.New(5.1)),
        });

        private static readonly Measurement<AngularUnit> Click = AngularUnit.MRad.New(0.1);

        [Fact]
        public void MarkAdjustment_IsRelativeToZeroMark()
        {
            var scale = CreateScale();
            scale.MarkAdjustment(scale.Find("3")).In(AngularUnit.MRad).Should().BeApproximately(0, 1e-12);
            scale.MarkAdjustment(scale.Find("5")).In(AngularUnit.MRad).Should().BeApproximately(3.1, 1e-12);
            scale.MarkAdjustment(scale.Find("1")).In(AngularUnit.MRad).Should().BeApproximately(-2.0, 1e-12);
        }

        [Fact]
        public void MarkAdjustment_NoZeroMark_AnglesAsIs()
        {
            var scale = CreateScale();
            scale.ZeroMark = null;
            scale.MarkAdjustment(scale.Find("4")).In(AngularUnit.MRad).Should().BeApproximately(3.4, 1e-12);
        }

        [Fact]
        public void ToAdjustment_MarkPlusClicks()
        {
            var scale = CreateScale();
            scale.ToAdjustment("4", 3, Click).In(AngularUnit.MRad).Should().BeApproximately(1.7, 1e-12);
            scale.ToAdjustment("4", -2, Click).In(AngularUnit.MRad).Should().BeApproximately(1.2, 1e-12);
            scale.ToAdjustment("4").In(AngularUnit.MRad).Should().BeApproximately(1.4, 1e-12);
            // the click may be in another unit than the marks
            scale.ToAdjustment("3", 1, AngularUnit.MOA.New(1)).In(AngularUnit.MOA).Should().BeApproximately(1, 1e-9);
        }

        [Fact]
        public void ToAdjustment_ClicksWithoutClickValue_Throws()
        {
            var scale = CreateScale();
            ((Action)(() => scale.ToAdjustment("4", 1))).Should().Throw<ArgumentException>();
        }

        [Fact]
        public void ToAdjustment_UnknownMark_Throws()
        {
            var scale = CreateScale();
            ((Action)(() => scale.ToAdjustment("11"))).Should().Throw<ArgumentException>();
        }

        [Fact]
        public void ToSetting_NearestMarkPlusClicks()
        {
            var scale = CreateScale();

            // 1.6 mrad: "4" (1.4) is nearest, +2 clicks
            var setting = scale.ToSetting(AngularUnit.MRad.New(1.6), Click);
            setting.Mark.Name.Should().Be("4");
            setting.Clicks.Should().Be(2);
            setting.Adjustment.In(AngularUnit.MRad).Should().BeApproximately(1.6, 1e-9);
            setting.Remainder.In(AngularUnit.MRad).Should().BeApproximately(0, 1e-9);

            // 2.8 mrad: "5" (3.1) is nearer than "4" (1.4), so the clicks go negative
            setting = scale.ToSetting(AngularUnit.MRad.New(2.8), Click);
            setting.Mark.Name.Should().Be("5");
            setting.Clicks.Should().Be(-3);

            // the exact mark needs no clicks
            setting = scale.ToSetting(AngularUnit.MRad.New(0), Click);
            setting.Mark.Name.Should().Be("3");
            setting.Clicks.Should().Be(0);
        }

        [Fact]
        public void ToSetting_RoundsToWholeClicks()
        {
            var scale = CreateScale();
            var setting = scale.ToSetting(AngularUnit.MRad.New(1.63), Click);
            setting.Mark.Name.Should().Be("4");
            setting.Clicks.Should().Be(2);
            setting.Remainder.In(AngularUnit.MRad).Should().BeApproximately(0.03, 1e-9);
        }

        [Fact]
        public void ToSetting_KeepsRequestedUnit()
        {
            var scale = CreateScale();
            var setting = scale.ToSetting(AngularUnit.MOA.New(5.5), Click);   // ~1.6 mrad
            setting.Mark.Name.Should().Be("4");
            setting.Adjustment.Unit.Should().Be(AngularUnit.MOA);
            setting.Remainder.Unit.Should().Be(AngularUnit.MOA);
            (setting.Adjustment.In(AngularUnit.MOA) + setting.Remainder.In(AngularUnit.MOA)).Should().BeApproximately(5.5, 1e-9);
        }

        [Fact]
        public void ToSetting_NoClickValue_OnlyMark()
        {
            var scale = CreateScale();
            var setting = scale.ToSetting(AngularUnit.MRad.New(1.6));
            setting.Mark.Name.Should().Be("4");
            setting.Clicks.Should().Be(0);
            setting.Adjustment.In(AngularUnit.MRad).Should().BeApproximately(1.4, 1e-9);
            setting.Remainder.In(AngularUnit.MRad).Should().BeApproximately(0.2, 1e-9);
        }

        [Fact]
        public void ToSetting_RoundTripsWithToAdjustment()
        {
            var scale = CreateScale();
            for (double a = -2.5; a <= 3.5; a += 0.05)
            {
                var setting = scale.ToSetting(AngularUnit.MRad.New(a), Click);
                scale.ToAdjustment(setting.Mark, setting.Clicks, Click).In(AngularUnit.MRad)
                    .Should().BeApproximately(setting.Adjustment.In(AngularUnit.MRad), 1e-9);
                Math.Abs(setting.Remainder.In(AngularUnit.MRad)).Should().BeLessThanOrEqualTo(0.05 + 1e-9);
            }
        }

        [Fact]
        public void EmptyScale_Throws()
        {
            ((Action)(() => new TurretScale().ToSetting(AngularUnit.MRad.New(1)))).Should().Throw<InvalidOperationException>();
        }

        [Fact]
        public void MissingZeroMark_Throws()
        {
            var scale = CreateScale();
            scale.ZeroMark = "7";
            ((Action)(() => scale.ToAdjustment("4"))).Should().Throw<InvalidOperationException>();
            ((Action)(() => scale.ToSetting(AngularUnit.MRad.New(1)))).Should().Throw<InvalidOperationException>();
        }

        [Fact]
        public void Clone_IsDeep()
        {
            var scale = CreateScale();
            var copy = scale.Clone();
            copy.Should().BeEquivalentTo(scale);
            copy.Marks.Should().NotBeSameAs(scale.Marks);
            copy.Marks[0].Should().NotBeSameAs(scale.Marks[0]);
        }

        private static Sight CreateSight() => new Sight(DistanceUnit.Centimeter.New(5.5), AngularUnit.MRad.New(0.1), AngularUnit.MRad.New(0.1))
        {
            VerticalScale = CreateScale(),
            HorizontalScale = new TurretScale(null, null, new[] { new TurretMark("L1", AngularUnit.MRad.New(1)) }),
        };

        [Fact]
        public void Sight_XmlRoundTrip()
        {
            var serializer = new SerializerRoundtrip();
            var xml = serializer.Serialize(CreateSight());
            xml["vertical-scale"].Should().NotBeNull();
            xml["horizontal-scale"].Should().NotBeNull();

            var sight = serializer.Deserialize<Sight>(xml);
            sight.VerticalScale.Should().BeEquivalentTo(CreateScale());
            sight.HorizontalScale.Name.Should().BeNull();
            sight.HorizontalScale.ZeroMark.Should().BeNull();
            sight.HorizontalScale.Marks.Should().HaveCount(1);
            sight.HorizontalScale.Marks[0].Name.Should().Be("L1");
            sight.HorizontalScale.Marks[0].Angle.Should().Be(AngularUnit.MRad.New(1));
        }

        [Fact]
        public void Sight_WithoutScales_XmlUnchanged()
        {
            var serializer = new SerializerRoundtrip();
            var xml = serializer.Serialize(new Sight(DistanceUnit.Inch.New(1.5), AngularUnit.MOA.New(0.25), AngularUnit.MOA.New(0.25)));
            xml["vertical-scale"].Should().BeNull();
            xml["horizontal-scale"].Should().BeNull();

            var sight = serializer.Deserialize<Sight>(xml);
            sight.VerticalScale.Should().BeNull();
            sight.HorizontalScale.Should().BeNull();
        }

        [Fact]
        public void Rifle_JsonRoundTrip()
        {
            // Sight's [JsonConstructor] used to take non-nullable clicks for nullable properties, and
            // System.Text.Json refused to deserialize a Sight, hence a Rifle, at all (1.1.13 and earlier)
            var rifle = new Rifle(CreateSight(),
                                  new ZeroingParameters(DistanceUnit.Meter.New(100), null, null),
                                  new Rifling(DistanceUnit.Millimeter.New(240), TwistDirection.Right));
            var rifle2 = JsonSerializer.Deserialize<Rifle>(JsonSerializer.Serialize(rifle));
            rifle2.Sight.SightHeight.Should().Be(rifle.Sight.SightHeight);
            rifle2.Sight.VerticalClick.Should().Be(rifle.Sight.VerticalClick);
            rifle2.Sight.HorizontalClick.Should().Be(rifle.Sight.HorizontalClick);
            rifle2.Sight.VerticalScale.Should().BeEquivalentTo(CreateScale());
            rifle2.Zero.Distance.Should().Be(rifle.Zero.Distance);

            var plain = new Sight(DistanceUnit.Inch.New(1.5), AngularUnit.MOA.New(0.25), AngularUnit.MOA.New(0.25));
            var plain2 = JsonSerializer.Deserialize<Sight>(JsonSerializer.Serialize(plain));
            plain2.VerticalClick.Should().Be(AngularUnit.MOA.New(0.25));
            plain2.VerticalScale.Should().BeNull();
        }

        [Fact]
        public void Sight_JsonRoundTrip()
        {
            var json = JsonSerializer.Serialize(CreateSight());
            var sight = JsonSerializer.Deserialize<Sight>(json);
            sight.VerticalScale.Should().BeEquivalentTo(CreateScale());
            sight.HorizontalScale.Marks.Should().HaveCount(1);

            json = JsonSerializer.Serialize(new Sight(DistanceUnit.Inch.New(1.5), AngularUnit.MOA.New(0.25), AngularUnit.MOA.New(0.25)));
            json.Should().NotContain("Scale");
        }
    }
}
