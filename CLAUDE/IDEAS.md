1) Reticle — DONE 2026-12-17 (1.1.14): ReticleDefinition.Description, SightHeight, ZeroDistance,
   VerticalOffset, Ammunition, Rifling — all optional, null when absent.

2) Hit probability

make an option to have absolute deviation for the wind and distance instead of %% (important to have error
in no-wind situation)
   — DONE 2026-12-18 (1.1.14): HitProbabilityParameters.DistanceErrorMode / WindErrorMode
   (HitProbabilityErrorMode.Percent default | Absolute) select DistanceErrorPercent vs DistanceError and
   WindErrorPercent vs WindError; the switch decides, not which value is filled. Absolute wind error is a
   one-sigma full-value crosswind (one extra trajectory run), so it scatters in calm air too.
   Same switch for MV: MuzzleVelocityDeviationMode selects MuzzleVelocityDeviationPercent vs
   MuzzleVelocityDeviation (absolute, any velocity unit).

3) Custom turrets, e.g. for PSO-1 where 1-10 means 100-1000m
   — DONE 2026-12-17 (1.1.14): TurretScale (marks = name + angle, ZeroMark = mark at zeroing), summed with
   the regular clicks; no interpolation between marks. Moved 2026-12-18 from Sight to
   ReticleDefinition.VerticalScale/HorizontalScale (the scale belongs to the scope), together with
   ReticleDefinition.VerticalClick/HorizontalClick; Sight keeps its clicks as the no-reticle fallback.

4) For open sight that sighted on 6-o-clock. not in center: we need also v-offset space
   — ALREADY THERE: ZeroingParameters.VerticalOffset (+ up) is used by CalculateZeroParameters;
   recorded on reticles too as ReticleDefinition.VerticalOffset (1.1.14).