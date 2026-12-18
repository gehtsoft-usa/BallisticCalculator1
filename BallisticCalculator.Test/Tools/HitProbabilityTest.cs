using System;
using System.Linq;
using AwesomeAssertions;
using BallisticCalculator.Tools;
using Gehtsoft.Measurements;
using Xunit;

namespace BallisticCalculator.Test.Tools
{
    public class HitProbabilityTest
    {
        private static (TrajectoryCalculator cal, Ammunition ammo, Atmosphere atmo, Rifle rifle, ShotParameters shot, Wind[] wind) Setup(double targetYd = 500)
        {
            var ammo = new Ammunition(
                weight: new Measurement<WeightUnit>(168, WeightUnit.Grain),
                ballisticCoefficient: new BallisticCoefficient(0.223, DragTableId.G7),
                muzzleVelocity: new Measurement<VelocityUnit>(2700, VelocityUnit.FeetPerSecond),
                bulletDiameter: new Measurement<DistanceUnit>(0.308, DistanceUnit.Inch),
                bulletLength: new Measurement<DistanceUnit>(1.210, DistanceUnit.Inch));
            var rifle = new Rifle(
                sight: new Sight(new Measurement<DistanceUnit>(1.5, DistanceUnit.Inch), Measurement<AngularUnit>.ZERO, Measurement<AngularUnit>.ZERO),
                zero: new ZeroingParameters(new Measurement<DistanceUnit>(100, DistanceUnit.Yard), null, null),
                rifling: new Rifling(new Measurement<DistanceUnit>(11, DistanceUnit.Inch), TwistDirection.Right));
            var atmo = new Atmosphere();
            var cal = new TrajectoryCalculator();
            var shot = new ShotParameters
            {
                Step = new Measurement<DistanceUnit>(25, DistanceUnit.Yard),
                MaximumDistance = new Measurement<DistanceUnit>(targetYd, DistanceUnit.Yard),
            };
            shot.Apply(cal.CalculateZeroParameters(ammo, atmo, rifle, rifle.Zero));
            var wind = new[] { new Wind(new Measurement<VelocityUnit>(10, VelocityUnit.MilesPerHour), new Measurement<AngularUnit>(90, AngularUnit.Degree)) };
            return (cal, ammo, atmo, rifle, shot, wind);
        }

        private static HitProbabilityParameters Params(double targetIn, double mvPct, double groupMoa, double rangePct, double windPct, int shots = 4000, int seed = 12345)
            => new HitProbabilityParameters
            {
                TargetSize = new Measurement<DistanceUnit>(targetIn, DistanceUnit.Inch),
                MuzzleVelocityDeviationPercent = mvPct,
                GroupSize = new Measurement<AngularUnit>(groupMoa, AngularUnit.MOA),
                DistanceErrorPercent = rangePct,
                WindErrorPercent = windPct,
                Shots = shots,
                Seed = seed,
            };

        [Fact]
        public void PerfectShooter_AllHitsDeadCenter()
        {
            var (cal, ammo, atmo, rifle, shot, wind) = Setup();
            var r = HitProbability.Estimate(cal, ammo, atmo, rifle, shot, wind, Params(10, 0, 0, 0, 0, shots: 500));

            r.HitProbability.Should().Be(1.0);
            r.Shots.Should().OnlyContain(s => Math.Abs(s.Horizontal.In(DistanceUnit.Inch)) < 1e-6 && Math.Abs(s.Vertical.In(DistanceUnit.Inch)) < 1e-6);
            r.ShotsFor50Percent.Should().Be(1);
            r.ShotsFor98Percent.Should().Be(1);
        }

        [Fact]
        public void Shots_CountAndProbabilityConsistent()
        {
            var (cal, ammo, atmo, rifle, shot, wind) = Setup();
            var r = HitProbability.Estimate(cal, ammo, atmo, rifle, shot, wind, Params(10, 1.0, 0.5, 5, 20));

            r.Shots.Count.Should().Be(4000);
            double radius = 5; // inches
            double fraction = (double)r.Shots.Count(s =>
                Math.Pow(s.Horizontal.In(DistanceUnit.Inch), 2) + Math.Pow(s.Vertical.In(DistanceUnit.Inch), 2) <= radius * radius) / r.Shots.Count;
            r.HitProbability.Should().BeApproximately(fraction, 1e-9);
            r.HitProbability.Should().BeInRange(0.0, 1.0);
        }

        [Fact]
        public void LargerGroup_LowersProbability()
        {
            var (cal, ammo, atmo, rifle, shot, wind) = Setup();
            var tight = HitProbability.Estimate(cal, ammo, atmo, rifle, shot, wind, Params(10, 1.0, 0.5, 5, 20));
            var loose = HitProbability.Estimate(cal, ammo, atmo, rifle, shot, wind, Params(10, 1.0, 3.0, 5, 20));

            loose.HitProbability.Should().BeLessThan(tight.HitProbability);
        }

        [Fact]
        public void ShootingPosition_WidensAndLowersProbability()
        {
            var (cal, ammo, atmo, rifle, shot, wind) = Setup();
            var supported = Params(20, 1.0, 1.0, 5, 20);        // multipliers default to 1
            var standing = Params(20, 1.0, 1.0, 5, 20);
            standing.HorizontalPositionMultiplier = 5;
            standing.VerticalPositionMultiplier = 4;

            var s = HitProbability.Estimate(cal, ammo, atmo, rifle, shot, wind, supported);
            var st = HitProbability.Estimate(cal, ammo, atmo, rifle, shot, wind, standing);

            st.HitProbability.Should().BeLessThan(s.HitProbability);
        }

        [Fact]
        public void SmallerTarget_LowersProbability()
        {
            var (cal, ammo, atmo, rifle, shot, wind) = Setup();
            var big = HitProbability.Estimate(cal, ammo, atmo, rifle, shot, wind, Params(12, 1.0, 1.0, 5, 20));
            var small = HitProbability.Estimate(cal, ammo, atmo, rifle, shot, wind, Params(4, 1.0, 1.0, 5, 20));

            small.HitProbability.Should().BeLessThan(big.HitProbability);
        }

        [Fact]
        public void ShotsToHit_FollowGeometricFormula()
        {
            var (cal, ammo, atmo, rifle, shot, wind) = Setup();
            var r = HitProbability.Estimate(cal, ammo, atmo, rifle, shot, wind, Params(6, 1.0, 1.0, 5, 20));

            r.HitProbability.Should().BeInRange(0.01, 0.99, "the scenario should be a partial hit rate for this test to be meaningful");
            int expected90 = (int)Math.Ceiling(Math.Log(1 - 0.90) / Math.Log(1 - r.HitProbability));
            r.ShotsFor90Percent.Should().Be(expected90);
            r.ShotsFor95Percent.Value.Should().BeGreaterThanOrEqualTo(r.ShotsFor90Percent.Value);
        }

        [Fact]
        public void SameSeed_Reproducible()
        {
            var (cal, ammo, atmo, rifle, shot, wind) = Setup();
            var a = HitProbability.Estimate(cal, ammo, atmo, rifle, shot, wind, Params(8, 1.0, 1.0, 5, 20, seed: 777));
            var b = HitProbability.Estimate(cal, ammo, atmo, rifle, shot, wind, Params(8, 1.0, 1.0, 5, 20, seed: 777));

            a.HitProbability.Should().Be(b.HitProbability);
        }

        [Fact]
        public void NullArguments_Throw()
        {
            var (cal, ammo, atmo, rifle, shot, wind) = Setup();
            var p = Params(10, 1, 1, 5, 20);
            ((Action)(() => HitProbability.Estimate(null, ammo, atmo, rifle, shot, wind, p))).Should().Throw<ArgumentNullException>();
            ((Action)(() => HitProbability.Estimate(cal, ammo, atmo, rifle, shot, wind, null))).Should().Throw<ArgumentNullException>();
        }

        [Fact]
        public void BadParameters_Throw()
        {
            var (cal, ammo, atmo, rifle, shot, wind) = Setup();
            ((Action)(() => HitProbability.Estimate(cal, ammo, atmo, rifle, shot, wind, Params(0, 1, 1, 5, 20))))
                .Should().Throw<ArgumentOutOfRangeException>();
            ((Action)(() => HitProbability.Estimate(cal, ammo, atmo, rifle, shot, wind, Params(10, -1, 1, 5, 20))))
                .Should().Throw<ArgumentOutOfRangeException>();
            ((Action)(() => HitProbability.Estimate(cal, ammo, atmo, rifle, shot, wind, Params(10, 1, 1, 5, 20, shots: 0))))
                .Should().Throw<ArgumentOutOfRangeException>();
            var badPosition = Params(10, 1, 1, 5, 20);
            badPosition.VerticalPositionMultiplier = 0;
            ((Action)(() => HitProbability.Estimate(cal, ammo, atmo, rifle, shot, wind, badPosition)))
                .Should().Throw<ArgumentOutOfRangeException>();
        }

        private static double Sd(System.Collections.Generic.IEnumerable<double> values)
        {
            var a = values.ToArray();
            double mean = a.Average();
            return Math.Sqrt(a.Sum(v => (v - mean) * (v - mean)) / (a.Length - 1));
        }

        private static HitProbabilityParameters AbsoluteWind(HitProbabilityParameters p, double mph)
        {
            p.WindErrorMode = HitProbabilityErrorMode.Absolute;
            p.WindError = new Measurement<VelocityUnit>(mph, VelocityUnit.MilesPerHour);
            return p;
        }

        private static HitProbabilityParameters AbsoluteDistance(HitProbabilityParameters p, double yards)
        {
            p.DistanceErrorMode = HitProbabilityErrorMode.Absolute;
            p.DistanceError = new Measurement<DistanceUnit>(yards, DistanceUnit.Yard);
            return p;
        }

        [Fact]
        public void AbsoluteWindError_ScattersWithNoWind()
        {
            var (cal, ammo, atmo, rifle, shot, _) = Setup();

            // Percent of a calm wind is nothing: no horizontal scatter at all.
            var pct = HitProbability.Estimate(cal, ammo, atmo, rifle, shot, null, Params(10, 0, 0, 0, 20));
            pct.Shots.Should().OnlyContain(s => Math.Abs(s.Horizontal.In(DistanceUnit.Inch)) < 1e-6);

            // A 2 mph absolute error scatters as a 2 mph crosswind drifts at the target.
            var abs = HitProbability.Estimate(cal, ammo, atmo, rifle, shot, null, AbsoluteWind(Params(10, 0, 0, 0, 0), 2));
            var calm = cal.Calculate(ammo, rifle, atmo, shot, null);
            var cross = cal.Calculate(ammo, rifle, atmo, shot,
                new[] { new Wind(new Measurement<VelocityUnit>(2, VelocityUnit.MilesPerHour), new Measurement<AngularUnit>(90, AngularUnit.Degree)) });
            double expected = Math.Abs(cross.Last(p => p != null).Windage.In(DistanceUnit.Inch) - calm.Last(p => p != null).Windage.In(DistanceUnit.Inch));

            expected.Should().BeGreaterThan(1);
            Sd(abs.Shots.Select(s => s.Horizontal.In(DistanceUnit.Inch))).Should().BeApproximately(expected, expected * 0.07);
            abs.Shots.Should().OnlyContain(s => Math.Abs(s.Vertical.In(DistanceUnit.Inch)) < 1e-6);
        }

        [Fact]
        public void AbsoluteWindError_MatchesEquivalentPercent()
        {
            var (cal, ammo, atmo, rifle, shot, wind) = Setup();   // 10 mph full crosswind: 2 mph is 20%
            var pct = HitProbability.Estimate(cal, ammo, atmo, rifle, shot, wind, Params(10, 0, 0, 0, 20));
            var abs = HitProbability.Estimate(cal, ammo, atmo, rifle, shot, wind, AbsoluteWind(Params(10, 0, 0, 0, 0), 2));

            double sdPct = Sd(pct.Shots.Select(s => s.Horizontal.In(DistanceUnit.Inch)));
            double sdAbs = Sd(abs.Shots.Select(s => s.Horizontal.In(DistanceUnit.Inch)));
            sdAbs.Should().BeApproximately(sdPct, sdPct * 0.03);
        }

        [Fact]
        public void AbsoluteDistanceError_MatchesEquivalentPercent()
        {
            var (cal, ammo, atmo, rifle, shot, wind) = Setup();   // 500 yd: 25 yd is 5%
            var pct = HitProbability.Estimate(cal, ammo, atmo, rifle, shot, wind, Params(10, 0, 0, 5, 0));
            var abs = HitProbability.Estimate(cal, ammo, atmo, rifle, shot, wind, AbsoluteDistance(Params(10, 0, 0, 0, 0), 25));

            abs.HitProbability.Should().BeApproximately(pct.HitProbability, 1e-9);
            for (int i = 0; i < pct.Shots.Count; i++)
                abs.Shots[i].Vertical.In(DistanceUnit.Inch).Should().BeApproximately(pct.Shots[i].Vertical.In(DistanceUnit.Inch), 1e-6);
        }

        private static HitProbabilityParameters AbsoluteMv(HitProbabilityParameters p, double fps)
        {
            p.MuzzleVelocityDeviationMode = HitProbabilityErrorMode.Absolute;
            p.MuzzleVelocityDeviation = new Measurement<VelocityUnit>(fps, VelocityUnit.FeetPerSecond);
            return p;
        }

        [Fact]
        public void AbsoluteMuzzleVelocityDeviation_MatchesEquivalentPercent()
        {
            var (cal, ammo, atmo, rifle, shot, wind) = Setup();   // 2700 ft/s: 27 ft/s is 1%
            var pct = HitProbability.Estimate(cal, ammo, atmo, rifle, shot, wind, Params(10, 1, 0, 0, 0));
            var abs = HitProbability.Estimate(cal, ammo, atmo, rifle, shot, wind, AbsoluteMv(Params(10, 0, 0, 0, 0), 27));

            Sd(pct.Shots.Select(s => s.Vertical.In(DistanceUnit.Inch))).Should().BeGreaterThan(0.5);
            for (int i = 0; i < pct.Shots.Count; i++)
            {
                abs.Shots[i].Vertical.In(DistanceUnit.Inch).Should().BeApproximately(pct.Shots[i].Vertical.In(DistanceUnit.Inch), 1e-6);
                abs.Shots[i].Horizontal.In(DistanceUnit.Inch).Should().BeApproximately(pct.Shots[i].Horizontal.In(DistanceUnit.Inch), 1e-6);
            }

            // The unit of the deviation does not have to match the muzzle velocity's.
            var metric = Params(10, 0, 0, 0, 0);
            metric.MuzzleVelocityDeviationMode = HitProbabilityErrorMode.Absolute;
            metric.MuzzleVelocityDeviation = new Measurement<VelocityUnit>(27 * 0.3048, VelocityUnit.MetersPerSecond);
            var m = HitProbability.Estimate(cal, ammo, atmo, rifle, shot, wind, metric);
            m.HitProbability.Should().BeApproximately(abs.HitProbability, 1e-9);
        }

        [Fact]
        public void ErrorMode_SwitchSelectsTheValue_NotWhatIsFilled()
        {
            var (cal, ammo, atmo, rifle, shot, wind) = Setup();
            var baseline = HitProbability.Estimate(cal, ammo, atmo, rifle, shot, wind, Params(10, 1, 1, 5, 20));

            // Percent mode with absolute values filled in: they are ignored.
            var pctFilled = Params(10, 1, 1, 5, 20);
            pctFilled.DistanceError = new Measurement<DistanceUnit>(100, DistanceUnit.Yard);
            pctFilled.WindError = new Measurement<VelocityUnit>(8, VelocityUnit.MilesPerHour);
            pctFilled.MuzzleVelocityDeviation = new Measurement<VelocityUnit>(100, VelocityUnit.FeetPerSecond);
            var a = HitProbability.Estimate(cal, ammo, atmo, rifle, shot, wind, pctFilled);
            a.Shots.Should().Equal(baseline.Shots);

            // Absolute mode with percentages filled in: they are ignored.
            var absClean = AbsoluteMv(AbsoluteDistance(AbsoluteWind(Params(10, 0, 1, 0, 0), 2), 25), 20);
            var absFilled = AbsoluteMv(AbsoluteDistance(AbsoluteWind(Params(10, 7, 1, 50, 90), 2), 25), 20);
            var b = HitProbability.Estimate(cal, ammo, atmo, rifle, shot, wind, absClean);
            var c = HitProbability.Estimate(cal, ammo, atmo, rifle, shot, wind, absFilled);
            c.Shots.Should().Equal(b.Shots);
        }

        [Fact]
        public void ErrorMode_ValidatesOnlyTheActiveValue()
        {
            var (cal, ammo, atmo, rifle, shot, wind) = Setup();

            ((Action)(() => HitProbability.Estimate(cal, ammo, atmo, rifle, shot, wind, AbsoluteWind(Params(10, 1, 1, 5, 0), -1))))
                .Should().Throw<ArgumentOutOfRangeException>();
            ((Action)(() => HitProbability.Estimate(cal, ammo, atmo, rifle, shot, wind, AbsoluteDistance(Params(10, 1, 1, 0, 20), -10))))
                .Should().Throw<ArgumentOutOfRangeException>();
            ((Action)(() => HitProbability.Estimate(cal, ammo, atmo, rifle, shot, wind, AbsoluteMv(Params(10, 0, 1, 5, 20), -5))))
                .Should().Throw<ArgumentOutOfRangeException>();

            // A negative value in the inactive mode is not looked at.
            ((Action)(() => HitProbability.Estimate(cal, ammo, atmo, rifle, shot, wind, AbsoluteWind(Params(10, 1, 1, 5, -20), 2))))
                .Should().NotThrow();
            ((Action)(() => HitProbability.Estimate(cal, ammo, atmo, rifle, shot, wind, AbsoluteMv(Params(10, -1, 1, 5, 20), 20))))
                .Should().NotThrow();
            var pctWithBadAbsolute = Params(10, 1, 1, 5, 20);
            pctWithBadAbsolute.DistanceError = new Measurement<DistanceUnit>(-10, DistanceUnit.Yard);
            pctWithBadAbsolute.WindError = new Measurement<VelocityUnit>(-2, VelocityUnit.MilesPerHour);
            pctWithBadAbsolute.MuzzleVelocityDeviation = new Measurement<VelocityUnit>(-20, VelocityUnit.FeetPerSecond);
            ((Action)(() => HitProbability.Estimate(cal, ammo, atmo, rifle, shot, wind, pctWithBadAbsolute)))
                .Should().NotThrow();
        }
    }
}
