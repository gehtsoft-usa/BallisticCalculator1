using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using BallisticCalculator.Reticle;
using BallisticCalculator.Reticle.Data;
using BallisticCalculator.Reticle.Draw;
using BallisticCalculator.Serialization;
using AwesomeAssertions;
using Gehtsoft.Measurements;
using Moq;
using Xunit;

namespace BallisticCalculator.Test.Reticle
{
    public class MilDotReticleTest
    {
        private static readonly double[] gExpectedBdcLevels = { -1, -2, -3, -4, 1, 2, 3, 4 };

        private static ReticleDefinition LoadShippedFile()
        {
            using var stream = typeof(MilDotReticleTest).Assembly.GetManifestResourceStream("BallisticCalculator.Test.resources.mildot.reticle");
            stream.Should().NotBeNull();
            var document = new XmlDocument();
            document.Load(stream);
            return new BallisticXmlDeserializer().Deserialize(document.DocumentElement, typeof(ReticleDefinition)) as ReticleDefinition;
        }

        private static void ShouldHaveBdcOnUpperAndLowerDots(ReticleDefinition reticle)
        {
            reticle.BulletDropCompensator.Should().HaveCount(gExpectedBdcLevels.Length);
            for (int i = 0; i < gExpectedBdcLevels.Length; i++)
            {
                var point = reticle.BulletDropCompensator[i];
                point.Position.X.In(AngularUnit.MRad).Should().Be(0);
                point.Position.Y.In(AngularUnit.MRad).Should().Be(gExpectedBdcLevels[i]);
                point.TextOffset.In(AngularUnit.MRad).Should().Be(1);
                point.TextHeight.In(AngularUnit.MRad).Should().Be(0.3);
            }
        }

        [Fact]
        public void Object_HasBdcOnUpperAndLowerDots()
            => ShouldHaveBdcOnUpperAndLowerDots(new MilDotReticle());

        [Fact]
        public void File_HasBdcOnUpperAndLowerDots()
            => ShouldHaveBdcOnUpperAndLowerDots(LoadShippedFile());

        [Fact]
        public void File_MatchesObject()
        {
            var fromFile = LoadShippedFile();
            var fromCode = new MilDotReticle();

            fromFile.Name.Should().Be(fromCode.Name);
            fromFile.Size.Should().Be(fromCode.Size);
            fromFile.Zero.Should().Be(fromCode.Zero);
            fromFile.Elements.Should().HaveCount(fromCode.Elements.Count);
            fromFile.BulletDropCompensator.Should().HaveCount(fromCode.BulletDropCompensator.Count);
            for (int i = 0; i < fromCode.BulletDropCompensator.Count; i++)
                fromFile.BulletDropCompensator[i].Should().Be(fromCode.BulletDropCompensator[i]);
        }

        [Fact]
        public void NearBdc_LongZero_LabelsUpperDot()
        {
            // .308 175 gr, 2600 ft/s, 3 in sight height, 300 yd zero: the bullet peaks at ~+1.2 mrad
            // around 100 yd, so the +1 mrad dot is crossed twice before the zero (on the way up and
            // on the way down) and a near BDC must label it with both ranges.
            var ammo = new Ammunition(
                weight: WeightUnit.Grain.New(175),
                ballisticCoefficient: new BallisticCoefficient(0.505, DragTableId.G1),
                muzzleVelocity: VelocityUnit.FeetPerSecond.New(2600),
                bulletDiameter: DistanceUnit.Inch.New(0.308),
                bulletLength: DistanceUnit.Inch.New(1.24));
            var rifle = new Rifle(
                sight: new Sight(DistanceUnit.Inch.New(3), AngularUnit.MRad.New(0.1), AngularUnit.MRad.New(0.1)),
                zero: new ZeroingParameters(DistanceUnit.Yard.New(300), null, null));
            var atmosphere = new Atmosphere();

            var calc = new TrajectoryCalculator();
            var shot = new ShotParameters()
            {
                Step = DistanceUnit.Yard.New(1),
                MaximumDistance = DistanceUnit.Yard.New(400),
            };
            shot.Apply(calc.CalculateZeroParameters(ammo, atmosphere, rifle, rifle.Zero));
            var trajectory = calc.Calculate(ammo, rifle, atmosphere, shot).Where(p => p != null).ToArray();

            var reticle = new MilDotReticle();
            var canvas = new Mock<IReticleCanvas>();
            canvas.Setup(c => c.Left).Returns(0);
            canvas.Setup(c => c.Right).Returns(12000);
            canvas.Setup(c => c.Top).Returns(0);
            canvas.Setup(c => c.Bottom).Returns(12000);
            canvas.Setup(c => c.Width).Returns(12000);
            canvas.Setup(c => c.Height).Returns(12000);

            // 12 mrad over 12000 px: 1000 px per mrad, centre at 6000. A label for the +1 mrad dot
            // is drawn at y = +1 - 0.3/2 = 0.85 mrad, i.e. 6000 - 850 = 5150 px.
            var labels = new List<(float y, string text)>();
            canvas.Setup(c => c.Text(It.IsAny<float>(), It.IsAny<float>(), It.IsAny<float>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<TextAnchor>()))
                .Callback<float, float, float, string, string, TextAnchor>((x, y, h, text, color, anchor) => labels.Add((y, text)));

            var controller = new ReticleDrawController(reticle, canvas.Object);
            controller.DrawBulletDropCompensator(trajectory, rifle.Zero.Distance, true, DistanceUnit.Yard, "black");

            // both crossings share one label, "up/down", instead of two labels drawn on top of each other
            var upperLabels = labels.Where(l => Math.Abs(l.y - 5150) < 1).ToArray();
            upperLabels.Should().HaveCount(1);
            var upper = upperLabels[0].text.Split('/').Select(double.Parse).ToArray();
            upper.Should().HaveCount(2, "the bullet crosses +1 mrad once climbing and once descending");
            upper[0].Should().BeInRange(40, 90);
            upper[1].Should().BeInRange(140, 200);

            // the lower dots are still labelled, inside the near zero
            labels.Count(l => l.y > 6000).Should().Be(4);
        }

        [Fact]
        public void FarBdc_LongZero_NoUpperLabels()
        {
            // past the zero the bullet only falls, so the upper dots must never get a far-BDC label
            var ammo = new Ammunition(
                weight: WeightUnit.Grain.New(175),
                ballisticCoefficient: new BallisticCoefficient(0.505, DragTableId.G1),
                muzzleVelocity: VelocityUnit.FeetPerSecond.New(2600));
            var rifle = new Rifle(
                sight: new Sight(DistanceUnit.Inch.New(3), AngularUnit.MRad.New(0.1), AngularUnit.MRad.New(0.1)),
                zero: new ZeroingParameters(DistanceUnit.Yard.New(300), null, null));
            var atmosphere = new Atmosphere();

            var calc = new TrajectoryCalculator();
            var shot = new ShotParameters()
            {
                Step = DistanceUnit.Yard.New(5),
                MaximumDistance = DistanceUnit.Yard.New(1000),
            };
            shot.Apply(calc.CalculateZeroParameters(ammo, atmosphere, rifle, rifle.Zero));
            var trajectory = calc.Calculate(ammo, rifle, atmosphere, shot).Where(p => p != null).ToArray();

            var canvas = new Mock<IReticleCanvas>();
            canvas.Setup(c => c.Width).Returns(12000);
            canvas.Setup(c => c.Height).Returns(12000);
            canvas.Setup(c => c.Right).Returns(12000);
            canvas.Setup(c => c.Bottom).Returns(12000);
            var ys = new List<float>();
            canvas.Setup(c => c.Text(It.IsAny<float>(), It.IsAny<float>(), It.IsAny<float>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<TextAnchor>()))
                .Callback<float, float, float, string, string, TextAnchor>((x, y, h, text, color, anchor) => ys.Add(y));

            new ReticleDrawController(new MilDotReticle(), canvas.Object)
                .DrawBulletDropCompensator(trajectory, rifle.Zero.Distance, false, DistanceUnit.Yard, "black");

            ys.Should().HaveCount(4);
            ys.Should().OnlyContain(y => y > 6000);
        }
    }
}
