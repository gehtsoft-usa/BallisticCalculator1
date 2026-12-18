# BallisticCalculator.Net

A lightweight LGPL .NET library that models projectile trajectories in the atmosphere
(air rifles, bows, firearms, artillery). NuGet package `BallisticCalculator`.
Sister ports exist in Go, Java and Rust (the Rust one also ships WASM and C FFI bindings). Status: BETA.

> **Work here without a global re-scan.** This file is the durable map of the engine and the
> `Gehtsoft.Measurements` library it is built on. The quick facts are up top; the reference
> sections (§2 onward) let you jump straight to the right source file:line instead of
> sweeping the tree. If behavior surprises you, re-check the cited file — treat this as a
> guide, not gospel.

## Method (the model in one paragraph)

A **3DOF (point-mass) model**. Origin: JBM ballistics v2 public C sources, ported to C#,
"deciphered" into readable physics, then optimized/extended with Litz's *Applied Ballistics*
ideas. Extensions over the original: a higher-accuracy drag curve (40+ approximation points
fitting per-node 2nd-degree polynomials, vs 5–6), NASA-based atmosphere (humid-air density,
barometric lapse), Litz spin-drift, and an adaptive integration step balancing speed vs
accuracy. The hot loop runs in **raw doubles** (bypassing `Measurement<T>`); the integrator is
**midpoint RK2 by default** at a ~10× coarser step (semi-implicit Euler still selectable via
`Integrator`). Claimed accuracy: within ~0.5% / 0.2 MOA of modern calculators. Full algorithm: §5.

---

## 1. Solution layout & dependencies (excludes `Experiment-*` and `CLAUDE/`)

| Project | Path | TFM | Purpose |
|---|---|---|---|
| BallisticCalculator | `BallisticCalculator/` | net8.0 | the engine (library) |
| BallisticCalculator.Test | `BallisticCalculator.Test/` | net8.0 | xUnit tests + reference-trajectory templates |
| BallisticCalculator.Debug | `BallisticCalculator.Debug/` | — | scratch/debug host |

Solution: `BallisticCalculator.sln`. Docs project + generated XML docs: `doc/`.
Public overview + risk notice: `README.md`.

Engine source, by concern (read the specific dir, not the whole tree):
- `BallisticCalculator/Calculations/` — `TrajectoryCalculator.cs` (integrator, `CalculateZeroParameters`,
  `Calculate`), `ShotParameters.cs`, `ZeroCalculatedParameters.cs`, `TrajectoryPoint.cs`,
  `BallisticMath.cs`, `DrgDragTableFactory.cs`, `Vector.cs`.
- `BallisticCalculator/Data/` — `Ammunition`, `Atmosphere`, `Wind`, `Rifle`, `Sight`,
  `Rifling`, `ZeroingParameters`, `TwistDirection`, `AmmunitionLibraryEntry`.
- `BallisticCalculator/Drag/` — `BallisticCoefficient`, standard tables `G1..RA4`,
  `DragTable`/`DragTableNode` (interpolation), `DrgDragTable` (custom `.drg` radar curves).
- `BallisticCalculator/Serialization/` — custom `BXml` XML serialization (classes also carry
  `System.Text.Json` attributes, so they serialize to both XML and JSON).
- `BallisticCalculator/Reticle/` — reticle model. `Resources/Calibers.csv` — embedded caliber data.
- `BallisticCalculator/Tools/` (namespace `BallisticCalculator.Tools`) — standalone helper utilities:
  `BallisticCoefficientConverter` (G1↔G7 etc., table-driven & velocity-aware),
  `BarrelTwist` (Miller stability forward/inverse: `Stability`, `RecommendedTwist`, `Recommend` →
  min/optimal/max `TwistRecommendation`), `MovingTargetLead` (crossing lead, linear & angular),
  `PointBlankRange` (`Analyze` → MPBR / danger-space corridor from a trajectory; `PointBlankAim` Center/Bottom),
  `RadarDragTableFactory` (`Create` → custom GC `DrgDragTable` from distance/velocity radar pairs),
  `HitProbability` (`Estimate` → Monte-Carlo WEZ over MV/group/range/wind errors + position multipliers;
  MV, range and wind errors are percent or absolute per `MuzzleVelocityDeviationMode`/`DistanceErrorMode`/
  `WindErrorMode` (one enum `HitProbabilityErrorMode`) — the switch, not
  which value is filled, decides; absolute wind error = a one-sigma crosswind, so it scatters in calm air).

Engine dependencies (`BallisticCalculator/BallisticCalculator.csproj`):
- **`Gehtsoft.Measurements` 1.1.19** — strongly-typed units (all physics quantities). See §2.
- `System.Runtime` 4.3.1.
- Embedded resource `Resources/Calibers.csv`.

Test stack: **xUnit v3** (`xunit.v3` 4.0.4; test project is an `Exe` — run with `dotnet run --project BallisticCalculator.Test`,
or `dotnet test --solution BallisticCalculator.sln`: the root `global.json` opts `dotnet test` into the Microsoft.Testing.Platform
mode, because the legacy VSTest mode refuses MTP 2.x on the .NET 10+ SDK; the positional `dotnet test X.sln` form and VSTest
`--logger`/`--collect` no longer work — the CI markdown report comes from `--report-xunit-markdown`, Sonar's coverage from
`coverlet.MTP`: `--coverlet --coverlet-output-format opencover` → `coverage.opencover.<timestamp>.xml`, TRX from `--report-xunit-trx`), **AwesomeAssertions** 9.6.0 (not FluentAssertions), Moq, NReco.Csv.
Canonical API usage: `BallisticCalculator.Test/Calculator/TrajectoryCalculatorTest.cs` (incl.
custom `DragTable` and `DrgDragTable.Open`); reference-template loading in `TableLoader.cs`.

## The `CLAUDE/` folder

`CLAUDE/` holds **current plans and their working data** — not part of the shipped project.
- `CLAUDE/DEFECTS.md` — known defects (open / fixed, with the release that carries the fix).
- `CLAUDE/IDEAS.md` — feature backlog.
- `CLAUDE/archive/` — finished plans and their data: `PLAN0.md` (3DOF review vs Hornady 4DOF),
  `PLAN1.md` (2026-07-22 review; still-open items: transonic analysis, BC truing from drops,
  spin-drift recalibration, aero-jump inclined-fire cos, BC-by-shape; also the measured proof that
  `SightAngle` converges in 2–3 iterations), `CORIOLIS.md`, `AERO_JUMP.md`, and `data/` (Hornady
  4DOF CSVs, `config.csv`, `DATA.md`, reference samples).

---

## 2. Gehtsoft.Measurements essentials

Everything physical is a `Measurement<TUnit>` (a struct wrapping `double Value` + `TUnit Unit`).
- **Source** (sibling repo, read when this section isn't enough): `../Gehtsoft.Measurements/`.
- Compiled + XML docs: `~/.nuget/packages/gehtsoft.measurements/1.1.19/lib/net8.0/` (net8.0 only —
  the package has no netstandard2.0 asset).
- The sibling repo also ships a `gehtsoft-measurements` skill (`SKILL/skills/gehtsoft-measurements/`)
  covering the whole public surface; it is **not** installed in this repo. Install it rather than
  re-deriving this section if you need more than the essentials below.
- ⚠️ 1.1.18 renamed `DensityUnit.OuncesPerCubicFeet` → `OuncesPerCubicInch` (the old name was always
  ounces per cubic *inch*; the old member survives but is `[Obsolete]`). We use only
  `KilogramPerCubicMeter` and `PoundsPerCubicFoot`, so nothing here was affected.

**Construction & access**
```csharp
new Measurement<DistanceUnit>(100, DistanceUnit.Yard)   // value + unit
100.As(DistanceUnit.Yard)                                // extension sugar
DistanceUnit.Yard.New(100)                               // unit-first sugar
m.Value                     // double, in its own unit
m.Unit                      // TUnit
m.In(DistanceUnit.Meter)    // double, converted to the requested unit
Measurement<DistanceUnit>.ZERO
Measurement<DistanceUnit>.Convert(1, DistanceUnit.Inch, DistanceUnit.Meter)  // static double->double
```

**Operators**: `+ -` (same unit), `* /` by scalar, comparisons. Nullable `Measurement<T>?` is
used for optional fields. For `Measurement<AngularUnit>`: instance `.Cos()` / `.Sin()` return `double`.

**`MeasurementMath`** (static helpers used by the engine):
`Atan(Measurement/Measurement)→Measurement<AngularUnit>`, `Tan/Cos/Sin(Measurement<AngularUnit>)→double`,
`Sqrt`, `Pow`, `Abs`, `Sign`, `KineticEnergy(weight, velocity)→Measurement<EnergyUnit>`,
`TravelTime`, `DistanceTraveled`, `Velocity`, `Pressure`, `Acos`, `Asin`.

**Unit enums (members that exist — use exact names):**
- `DistanceUnit`: Millimeter, Centimeter, Meter, Kilometer, Inch, Foot, Yard, Mile, NauticalMile, Line, RussianLine, Point, Pica.
- `VelocityUnit`: MetersPerSecond, KilometersPerHour, FeetPerSecond, MilesPerHour, Knot.
- `AngularUnit`: Radian, Degree, MOA, **MRad** (milliradian), Mil, Gradian, Turn, Thousand, Percent, **CmPer100Meters**, **InchesPer100Yards**.
- `WeightUnit`: Grain, Gram, Kilogram, Ounce, Pound, Dram, TroyOz, Tonne, USTonne, UKTonne, Neuton.
- `PressureUnit`: Pascal, KiloPascal, Bar, Atmosphere, **InchesOfMercury**, MillimetersOfMercury, PoundsPerSquareInch.
- `TemperatureUnit`: Celsius, Fahrenheit, Kelvin, Rankin, Reaumur, Delisle.
- `EnergyUnit`: Joule, **FootPound**, BTU, Wh, kWh, HpH.
- `DensityUnit`: KilogramPerCubicMeter, PoundsPerCubicFoot (used internally for air density).
- `AccelerationUnit`: EarthGravity, MeterPerSecondSquare (used for gravity conversion).

---

## 3. Data model (`BallisticCalculator/Data/`, `Drag/`, `Calculations/`)

### Ammunition (`Data/Ammunition.cs`)
```csharp
new Ammunition(Measurement<WeightUnit> weight,
               BallisticCoefficient ballisticCoefficient,
               Measurement<VelocityUnit> muzzleVelocity,
               Measurement<DistanceUnit>? bulletDiameter = null,   // required for drift
               Measurement<DistanceUnit>? bulletLength   = null)   // required for drift
```
- `BulletDiameter` **and** `BulletLength` are optional but **both required for spin-drift/gyro**.
- `GetBallisticCoefficient()` returns the BC directly when `ValueType==Coefficient`; when
  `FormFactor`, computes `weight_gr/7000 / diameter_in² / formFactor` (needs diameter & weight).

### BallisticCoefficient (`Drag/BallisticCoefficient.cs`) — a struct
```csharp
new BallisticCoefficient(0.325, DragTableId.G7)                              // coefficient
new BallisticCoefficient(1.0, DragTableId.GC, BallisticCoefficientValueType.FormFactor)
```
- Fields: `Value`, `Table` (`DragTableId`), `ValueType` (`Coefficient` | `FormFactor`).
- Text form parses/serializes like `"0.325G7"`, `"F1GC"`, or `"0.132RA4"` (leading `F` = form
  factor; the trailing table id is the longest matching `DragTableId` name, so 3-char ids like
  `RA4` round-trip — not a fixed 2 chars).

### Rifle / Sight / Rifling / ZeroingParameters
```csharp
new Rifle(Sight sight, ZeroingParameters zero, Rifling rifling = null)      // rifling optional
new Sight(Measurement<DistanceUnit> sightHeight,
          Measurement<AngularUnit> verticalClick, Measurement<AngularUnit> horizontalClick)
reticle.VerticalScale / HorizontalScale = new TurretScale(name, zeroMark, new[] { new TurretMark("3", angle), ... })
                                                          // on ReticleDefinition, not Sight; also reticle.VerticalClick/HorizontalClick
new Rifling(Measurement<DistanceUnit> riflingStep, TwistDirection direction) // step = dist/turn
new ZeroingParameters(Measurement<DistanceUnit> distance, Ammunition ammunition, Atmosphere atmosphere)
```
- **Custom turret scale** (`Data/TurretScale.cs`, `TurretMark`, `TurretSetting`), optional per axis on the
  **reticle** (`ReticleDefinition.VerticalScale`/`HorizontalScale` — a scale belongs to the scope, not to `Sight`):
  labeled marks (e.g. PSO-1 `1`..`10`) each with an angle from a common origin; `ZeroMark` = the mark the turret
  sits on at zeroing (adjustment = mark angle − zero-mark angle; null ⇒ angles are already relative). Summed with
  the regular clicks: `ToAdjustment(mark, clicks, clickValue)`; inverse `ToSetting(angle, clickValue)` = nearest
  mark + rounded clicks (may be negative) + `Remainder`. No interpolation between marks. The engine never reads
  it — the resulting angle goes into `ShotDropAdjustment`/`ShotWindageAdjustment` as before. XML:
  `<vertical-scale data-type="turret-scale" name=".." zero-mark="3"><marks><turret-mark name="1" angle="0mrad"/>…`
  inside `<reticle>`. **Click values**: `ReticleDefinition.VerticalClick`/`HorizontalClick` (optional, the scope's
  standard turrets) take precedence; `Sight.VerticalClick`/`HorizontalClick` are the fallback for shooting without
  a reticle. The library has no resolver for that — the caller picks, and passes the click to `ToAdjustment`/`ToSetting`.
- `TwistDirection` (`Data/TwistDirection.cs`): `Left` (drifts left), `Right` (drifts right).
- `ZeroingParameters.VerticalOffset` (nullable) offsets the zero impact point (+ up);
  `HorizontalOffset` (nullable) offsets it horizontally (+ left, − right — same sign as `Windage`).
- `Zero.Ammunition`/`Zero.Atmosphere` override the shot's ammo/atmo *for zeroing only* when set.

### Atmosphere (`Data/Atmosphere.cs`) — immutable, derived fields computed in ctor
```csharp
new Atmosphere()                                                   // sea level, 29.95 inHg, 15C, 78% RH
new Atmosphere(alt, pressure, temperature, humidity)               // pressure = station pressure AT altitude
new Atmosphere(alt, pressure, bool pressureAtSeaLevel, temperature, humidity)
Atmosphere.CreateICAOAtmosphere(altitude, humidity=0)              // ICAO standard, 29.92 inHg / 59F base
```
- **`humidity` is a fraction 0..1**, NOT percent (0.78 default). Divide percent inputs by 100.
- 4-arg ctor => `pressureAtSeaLevel=false` (the value is the actual pressure at that altitude).
  With `pressureAtSeaLevel=true` and altitude>0 it back-computes station pressure.
- Default pressure is **29.95** inHg (not 29.92); ICAO helper uses 29.92.
- Computes `Density` (kg/m³), `SoundVelocity` (m/s) and `DensityAltitude` (m) up front. Internal
  `AtAltitude(alt, out densityFactor, out mach)` gives density ratio vs `StandardDensity`
  (0.076474 lb/ft³) and local Mach speed — called along the trajectory as the bullet changes altitude.
- **`DensityAltitude`** — the standard-atmosphere altitude with this atmosphere's density (humidity
  included), i.e. the one number that summarizes the air's effect on drag. Inverts the same barometric
  law `ρ(h)/ρ(0) = (1 + Lh/T₀)^(k−1)` the forward model uses, so a standard atmosphere at *h* returns
  exactly *h*. ⚠️ Its baseline is the sea-level density derived from the ICAO constants (29.92 inHg /
  288.15 K / 287.058), **not** `StandardDensity` — those differ by ~0.005%, which is ~1.9 ft of DA.
  Don't "unify" them; `StandardDensity` is the drag normalization, this is the ICAO reference.

### Wind (`Data/Wind.cs`)
```csharp
new Wind(Measurement<VelocityUnit> velocity, Measurement<AngularUnit> direction,
         Measurement<DistanceUnit>? maximumRange = null)
```
- **Direction convention**: 0° = toward target (tailwind→headwind axis), 90° = from the right,
  270°/−90° = from the left, 180° = toward shooter.
- `Calculate` takes `Wind[]`; multiple winds must be sorted ascending by `MaximumRange` (each
  applies out to its `MaximumRange`; last/`null` applies to the end).

### ShotParameters (`Calculations/ShotParameters.cs`)
```csharp
new ShotParameters {
    Step, MaximumDistance,               // output table granularity & extent
    ZeroDropAdjustment,                  // REQUIRED — vertical barrel elevation (formerly SightAngle);
                                         //   from CalculateZeroParameters (or shot.Apply(...))
    ZeroWindageAdjustment = null,        // horizontal zero (+ left); usually set via Apply
    ShotDropAdjustment    = null,        // extra elevation clicks for this shot (+ up)
    ShotWindageAdjustment = null,        // extra windage clicks for this shot (+ left)
    ShotAngle = null,                    // line-of-sight incline, + up / - down
    CantAngle = null,
    BarrelAzimuth = null,                // compass bearing, 0°=N clockwise→E; scalar into Coriolis only
    Latitude = null                      // geographic latitude (N +, S −); null ⇒ no Earth rotation
}
shot.Apply(ZeroCalculatedParameters)     // copies ZeroDropAdjustment + ZeroWindageAdjustment
```
- Launch accumulates the angles: vertical = `ZeroDropAdjustment` + `ShotDropAdjustment` + `ShotAngle`;
  horizontal = `ZeroWindageAdjustment` + `ShotWindageAdjustment`. Positive windage tilts left (seeds
  `+vz`), so a +N windage adjustment cancels an −N (right) drift. Absent windage ⇒ `vz=0`, bit-identical.
- `BarrelAzimuth` **does not tilt the trajectory** (it did, buggily, pre-Coriolis) — the bullet is
  always integrated along the line of fire. It and `Latitude` only orient the Coriolis/Eötvös terms.
- `Latitude` set (with `BarrelAzimuth` optional) enables Coriolis (§5 Coriolis subsection). Both `null`
  and `Az ∈ {0, null}` are exact no-ops vs the pre-Coriolis engine.

### ZeroCalculatedParameters (`Calculations/ZeroCalculatedParameters.cs`)
Result of `CalculateZeroParameters`: `ZeroDropAdjustment` (`Measurement<AngularUnit>`) and
`ZeroWindageAdjustment` (`Measurement<AngularUnit>?`, null when there's nothing to correct
horizontally). Feed to a shot via `shot.Apply(...)`, or read `.ZeroDropAdjustment` directly.

### TrajectoryPoint (`Calculations/TrajectoryPoint.cs`) — one output row
Read-only properties: `Time` (TimeSpan), `Distance` (along LoS), `DistanceFlat`,
`Velocity`, `Mach`, `Drop` (vs line of sight), `DropFlat` (vs muzzle), `Windage`
(**left +, right −**; includes spin drift when drift is enabled and Coriolis when `Latitude` is set), `Energy`,
`LineOfSightElevation`, `LineOfDepartureElevation`, `DropAdjustment` (angular),
`WindageAdjustment` (angular), `OptimalGameWeight`, `GyroscopicStability` (nullable — Miller Sg at the
point, `Sg₀·(v₀/v)^1.25`; null unless rifling + bullet dims supplied). `Drop` at the muzzle = −sight height.

---

## 4. Drag tables (`BallisticCalculator/Drag/`)

- `DragTable` abstract base; concrete standard tables `G1,G2,G5,G6,G7,G8,GI,GS,RA4` (each a
  hardcoded `DragTableDataPoint[]` of `(Mach, DragCoefficient)`). Point counts e.g. **G1=81,
  G7=86** points, Mach 0→5. `DragTable.Get(DragTableId)` returns a thread-safe `Lazy<T>` singleton.
- **`GC` = custom**: `Get(GC)` throws; you must pass a `DragTable` instance directly to
  `CalculateZeroParameters`/`Calculate`.
- The hot-loop drag-node walk is guarded against running off the ends, so a custom/`.drg` table whose
  Mach range doesn't reach the trajectory's low end clamps to the floor node instead of throwing.
- **Interpolation**: the ctor fits, per interior point, a 2nd-degree polynomial over the three
  adjacent points → each `DragTableNode` stores coefficients `A,B,C` with
  `CalculateDrag(mach) = C + mach*(B + A*mach)` (`DragTableNode.cs`). `Find(mach)` is a binary
  search to the **nearest** node; the hot loop then walks `Previous` as velocity drops.
- **Custom radar/measured curves — `DrgDragTable`** (`Drag/DrgDragTable.cs`):
  `DrgDragTable.Open(stream|fileName)` parses `.drg` files. Format: header line
  `CFM|BRL, name, weight(kg), diameter(m), length(m), source`; then point lines `"<Cd> <Mach>"`
  (whitespace-separated, Cd first). `TableId==GC`; exposes an `AmmunitionLibraryEntry`.
  Fields 1–4 are required; **5 (bullet length, m) and 6 (source) are optional and round-trip**
  through `Save` — a zero/absent length gives `BulletLength == null`, an absent source defaults
  to `"drg file"`. Caliber, ammunition type, barrel length **and muzzle velocity** have **no slot in
  the format** and are lost on save (`Open` stamps a 500 m/s MV placeholder). `CFM` and `BRL` are
  read identically (only the tag differs); `Save` always writes `CFM`.
  Construction: `Open` (file/stream), `DrgDragTableFactory.Build` (scale a standard curve by a
  BC-vs-Mach profile), `RadarDragTableFactory.Create` (from velocity readings; optional
  `bulletLength`/`source`), or the **public ctor** `new DrgDragTable(points, name, weight,
  diameter, bulletLength = null, source = null, muzzleVelocity = null)` — params mirror the
  header fields; validates ≥2 points, ascending Mach. Metadata is readable *and* mutable
  post-construction via `table.Ammunition` (public getter over a mutable entry).
- **One Cd scale everywhere — the file's.** `Open`, the public ctor, `RadarDragTableFactory.Create`
  and `DrgDragTableFactory.Build` all hold the projectile's **physical Cd** and all pair with
  **form factor 1** (so `BC_eff = SD`). So **run any `DrgDragTable` with `table.Ammunition.Ammunition`**
  and `Build`→`Save`→`Open` round-trips (only the MV is lost — no header slot). `Build` therefore
  **requires weight + diameter** and **overwrites** the entry's BC with the form-factor-1 `GC` value.
  Before 1.1.11.3 `Build` returned `Cd/BC` and needed `coefficient 1.0` instead; see `BREAKING_CHANGES.md`.

---

## 5. TrajectoryCalculator (`Calculations/TrajectoryCalculator.cs`)

Two public methods (note `CalculateZeroParameters`'s arg order is ammo, **atmo, rifle**, zero):

```csharp
// Solves drop + windage zero by driving the full Calculate trajectory (drift/Coriolis/aero-jump
// folded in). Returns ZeroCalculatedParameters; feed to a shot via Apply or read .ZeroDropAdjustment.
ZeroCalculatedParameters CalculateZeroParameters(Ammunition, Atmosphere, Rifle, ZeroingParameters zero,
                                    ShotParameters shot = null,          // only ShotAngle/Azimuth/Latitude used
                                    Wind[] wind = null,                  // optional; calm by default
                                    DragTable dragTable = null,          // required if BC table == GC
                                    Measurement<DistanceUnit>? accuracy = null);   // default 0.1 mm

TrajectoryPoint[] Calculate(Ammunition, Rifle, Atmosphere, ShotParameters shot,
                            Wind[] wind = null, DragTable dragTable = null);
```

Tunable properties: `Integrator` (`IntegrationMethod.MidpointRK2` default | `Euler`),
`MaximumCalculationStepSize` (default **1 m**). Static: `MaximumDrop` (**10000 ft** — stop),
`MinimumVelocity` (**50 ft/s** — stop). **Thread-safe**: one configured instance is safe for
concurrent `Calculate`/`CalculateZeroParameters` (don't mutate `Integrator`/step mid-run).

### Algorithm
- Integration in raw doubles (the hot loop avoids `Measurement<T>` overhead). Default **midpoint RK2**
  (two drag evals/step, 2nd-order); **semi-implicit Euler** selectable via `Integrator`. Unit
  conventions inside the loop: velocity in the muzzle-velocity's unit; position in meters; altitude in
  the atmosphere's unit; time truncated to `TimeSpan` tick precision.
- **Calculation step** (`GetCalculationStep`): output `Step` is halved, then if still larger than
  `MaximumCalculationStepSize` it is divided down by powers of ten (~11 cm actual step for a 25 yd
  output step at the 1 m default). The sub-step crossing each output range is shortened so rows land
  on the requested distance. `CalculateZeroParameters` drives `Calculate`, so it uses the same
  configured integrator/step.
- **Drag** per step: `accel = PIR * (velUnit→fps) * (1/BC) * densityFactor * Cd(mach) * |v_air|`
  where **`PIR = 2.08551e-04 = (π/8)·(ρ0/144)`**, `v_air = v − wind`, `Cd` from the drag node.
  Velocity is decremented by `dt*drag*v_air`; then gravity `earthGravity*dt` on the vertical.
- **Mach** uses the *air-relative* speed; the drag node walks `Previous` as Mach falls.
- **Sound speed / density** are refreshed only when altitude changes by >1 m (perf guard).
- **`CalculateZeroParameters`**: Newton-iterates (≤100 passes) the vertical **and** horizontal
  barrel adjustments, each pass driving `Calculate` to `zero.Distance` (as a single output step) and correcting drop→`VerticalOffset`
  and windage→`HorizontalOffset` within `accuracy` (default 0.1 mm). Because it uses the full trajectory,
  spin drift, Coriolis (if `Latitude` supplied), aero jump and wind are folded into the zero. Windage
  stays `null` when there's nothing to correct.
- **Termination**: velocity < 50 ft/s — **total or horizontal (`vx`)**, see the `dt` note below —
  drop below −10000 ft, or output array full. Steep-angle shots can end one output step early.
- **`dt = effectiveCalcStep / vx`** (horizontal velocity), quantized to `TimeSpan` tick precision to
  match the pre-doubles engine, then floored at one tick (`MinimumTimeStepSeconds = 1e-7`). The
  quantization returns **0** for a sub-tick step, which stalls the loop forever (every termination
  condition is reached through `rx`); the floor never over-advances, because a floored step covers at
  least what the step it replaced would have. ⚠️ Both the quantization and the `/vx` are fragile —
  don't "simplify" the expression: `Math.Round(x * 1e-7) / 1e7` instead of `* 1e7` silently pins `dt`
  to the floor on every step (a 1000 yd zero then takes ~114k steps per pass and looks like a hang).
- **Non-integrable inputs throw** (`Calculate`, both new in 1.1.13, `InvalidOperationException`-derived):
  `TrajectoryCannotBeCalculatedException` when a step doesn't move the projectile downrange
  (`rx <= rxBefore`) or `velocityMag` isn't finite — the drop/velocity limits compare false against
  NaN, so a blown-up velocity used to reach the output. `CalculateZeroParameters` translates it into
  `ZeroRangeCantBeReachedException` (also thrown for a missing row at the zero distance and for
  non-convergence in 100 passes). A **non-positive or non-finite BC** is rejected up front with
  `ArgumentOutOfRangeException`.
- ⚠️ **Why `vx` is in the termination test**: `dt` explodes when `vx` decays while the projectile keeps
  falling, because `MinimumVelocity` on the *total* speed is satisfied by `vy` alone. Measured on an
  8 gr / 0.02 BC pellet at 1000 yd: `vx` = 0.29 ft/s with |v| = 125 ft/s gave **dt = 8 s**, the RK2
  midpoint `vmx` went negative and `rx` walked backwards (previously an endless spin, then the throw
  above). The `vx < minimumVelocity` break ends such a run as a short table and caps `dt` at
  `effectiveCalcStep / minimumVelocity` (~30 ms). No normal shot comes near it — an 80° plunge at
  400 m/s still has `vx` ≈ 230 ft/s — and a reachable 1000 yd zero is nowhere close: its crossing
  step is ~0.2 m at `dt` ~4.7e-4 s. So the **large** `dt` end is the dangerous one, not the sub-tick end.

### Drift / spin drift (only if `Rifling != null && BulletDiameter != null && BulletLength != null`)
- **Miller stability** `Sg` (`CalculateStabilityCoefficient`):
  `sd = 30·w / (t²·d³·L·(1+L²))` with `t=twist/d`, `L=length/d`, `w` in grains, `d` in inches;
  `× fv = (mv/2800)^(1/3)` `× ftp = ((T°F+460)/519)·(29.92/P_inHg)`.
- **Spin drift** added to windage: `driftFactor · time^1.83 · dir · (inch→m)`,
  `driftFactor = 1.25·(Sg + 1.2)`, `dir = −1` for right twist, `+1` for left.
- ⚠️ Spin drift is **folded into `Windage`** — there is no separate spin-drift output.
- The same gate also enables **aerodynamic (crosswind) jump**, which adds a vertical term to `Drop`
  — see the aerodynamic-jump subsection below.

### Coriolis / Eötvös (only if `ShotParameters.Latitude != null`)
Earth-rotation deflection, applied as **per-output-point closed-form corrections** (not per-step
integration — TOF/velocity/range are untouched). Matches the field references (Ballistic Explorer +
Kestrel, which agree to ~0.4%); see `CLAUDE/archive/CORIOLIS.md`. Constants `Ω = 7.2921159e-5 rad/s`,
`g = 9.80665 m/s²`. `φ = Latitude` (N +, S −), `AZ = BarrelAzimuth` (0° = N, clockwise → E, scalar).
- **Azimuth is decoupled from the trajectory** (`:261-263`): the bullet is always integrated along
  `x` (`vz = 0`); azimuth/latitude only feed the terms below. This also removed the old
  `BarrelAzimuth ≈ 90°` divide-by-zero. Inert (bit-identical) when `Latitude = null`, and for
  `Az ∈ {0, null}`.
- **Horizontal** (folded into `Windage`, alongside spin drift): `Δwindage = −Ω·sinφ·Range·TOF`
  (right in N hemisphere ⇒ negative in our left +/right − sign). Azimuth-independent.
- **Vertical Eötvös** (modelled as modified gravity `g_eff = g − 2Ω·cosφ·sinAZ·V₀`): scales the
  **gravitational fall below the vacuum bore line** by `vRatio = g_eff/g`, leaving launch/sight
  geometry (hence the exact −sightHeight muzzle drop) untouched. East ⇒ less drop, West ⇒ more;
  hemisphere-symmetric (`cos φ`). Applied to both `Drop` and `DropFlat`.
- **In `CalculateZeroParameters`** the term is folded into the zero when `Latitude` is supplied via the
  optional shot (it drives the full trajectory); at a 100 yd zero the effect is <0.02 MOA. Accuracy vs
  BE: windage ~exact, drop within ~0.16% (drag-baseline-limited).

### Aerodynamic (crosswind) jump (only if `Rifling + BulletDiameter + BulletLength`, i.e. same gate as spin drift)
Vertical deflection from a **horizontal crosswind** on a spin-stabilized bullet — Litz *Applied
Ballistics* Eq 5.4 (`CLAUDE/archive/AERO_JUMP.md`). A **constant angle at all ranges** (imparted at the muzzle),
folded into `Drop`/`DropFlat` (the vertical mirror of how spin drift folds into `Windage`):
- `Y[MOA per mph] = 0.01·Sg − 0.0024·L + 0.032`, `Sg` = Miller stability, `L` = bullet length in
  calibers (`BulletLength/BulletDiameter`). Both reuse the spin-drift intermediates — no new inputs.
- Applied as `drop += aeroJumpAngleRad · distance` (range-linear), after the Eötvös scaling. Muzzle
  crosswind only (first wind zone). **Up** for a wind from the right with a **right** twist; sign flips
  for left twist / wind from the left. Folded into the zero when wind is passed to `CalculateZeroParameters`.
- Validated against Hornady 4DOF: cuts the wind-case drop error ~0.83 MOA → ~0.11 MOA (residual is
  Eq 5.4 with our Miller `Sg` running ~14% above 4DOF's effective jump). Inclined-fire `cos` projection
  not yet applied (deferred).

### Wind vector (`WindVectorRaw`)
Decomposes wind into range/cross components using the shot's sight+shot angle and cant; a
crosswind with a shot angle produces a small vertical component.

---

## 6. Other physics constants & formulas
- Air density (`Atmosphere.CalculateDensity`): humid-air model via Herman Wobus saturated-vapor
  polynomial; dry const 287.058, vapor const 461.495 J/(kg·K).
- Sound velocity: `331.3·sqrt(T_K/273.15)` m/s (`Atmosphere.CalculateSoundVelocity`; corrected in `48d1209` from the old `331·sqrt(T_K/273)`).
- Pressure vs altitude: barometric with lapse `−0.0065 K/m`, `g=9.80665`, `M=0.0289644`,
  `R=8.31432`.
- `OptimalGameWeight = w_gr² · v_fps³ · 1.5e-12` (lb) (`BallisticMath.cs`).
- Angular adjustment: `CalculateAdjustment(linear, distance) = atan(linear/distance)`
  (0 when distance ≤ 0).

---

## 7. Gotchas checklist
- **Humidity is 0..1**, not percent.
- **Pressure**: the 4-arg `Atmosphere` ctor treats the value as *station pressure at altitude*.
- **Drift needs all three**: `Rifling` + `BulletDiameter` + `BulletLength`, else windage is
  wind-only and no spin drift / gyro.
- **Windage sign**: left positive, right negative. **Drop** at muzzle = −sight height.
- **`Windage` includes spin drift** when drift is on, **and Coriolis** when `Latitude` is set — not
  separable from the output alone.
- **Coriolis needs `Latitude`** (N +, S −); `BarrelAzimuth` (0° = N clockwise) no longer tilts the
  path — it only orients the Eötvös term. `CalculateZeroParameters` includes it when `Latitude` is
  passed via its optional shot (it drives the full trajectory).
- **Aerodynamic (crosswind) jump** rides on the **same gate as spin drift** (`Rifling` +
  `BulletDiameter` + `BulletLength`): with those set, a crosswind adds a vertical term to `Drop` too,
  not just windage. So enabling spin-drift inputs also changes `Drop` under wind.
- **`CalculateZeroParameters` must be run and applied** (`shot.Apply(...)` or set
  `ShotParameters.ZeroDropAdjustment`) before `Calculate`; its arg order is ammo, **atmo, rifle**, zero.
  `ShotAngle` is *added* to barrel elevation inside `Calculate`.
- **`GC` custom BC** requires passing the `DragTable` to both `CalculateZeroParameters` and `Calculate`.
- **Run a custom `DrgDragTable` with `table.Ammunition.Ammunition`** (§4) — every construction path
  stamps the form-factor-1 `GC` value that matches its physical-Cd points. Pairing such a table with
  `coefficient 1.0` instead is a silent `1/SD` drag error (2.8× for a 285 gr .338), not an exception.
- **A published drag report's CD/BC columns and its velocity table may not share an air density.**
  In both Warner Tool sheets (`resources/warner_*.txt`) the CD/BC columns are the density-independent
  aerodynamic values while the velocity table is raw measurement at ~0.77 density (a warm day on the
  6000 ft NM Tech/EMRTC ranges), so feeding the multi-BC column a sea-level atmosphere is 14–24 %
  slow at 1500 yd. Only two atmosphere numbers reach the trajectory — density factor and speed of
  sound — and they are jointly identifiable from such a report, but the alt/pressure/temp/humidity
  split behind them is not. Humidity is a <1 % lever and runs backwards from intuition (vapour is
  lighter than air, so **dry** air is denser). `WarnerReportTest` cross-checks the two tables.
- **50 ft/s floor & early stop**: subsonic long-range or steep-angle runs may return fewer rows
  than `MaximumDistance/Step + 1`; guard for trailing `null`s in the returned array.
- **`Calculate` can throw** since 1.1.13 — it is no longer "returns a table or fewer rows". Degenerate
  inputs (BC ≤ 0 or non-finite ⇒ `ArgumentOutOfRangeException`) and an integration that stops advancing
  or blows up (⇒ `TrajectoryCannotBeCalculatedException`) are reported instead of hanging or returning
  garbage rows. Both are `ArgumentException`/`InvalidOperationException`-derived, so existing catch
  blocks for those keep working. See §5 for the mechanisms.

---

## 8. Minimal usage

```csharp
var ammo = new Ammunition(
    weight:  new Measurement<WeightUnit>(220, WeightUnit.Grain),
    ballisticCoefficient: new BallisticCoefficient(0.325, DragTableId.G7),
    muzzleVelocity: new Measurement<VelocityUnit>(2600, VelocityUnit.FeetPerSecond),
    bulletDiameter: new Measurement<DistanceUnit>(0.308, DistanceUnit.Inch),
    bulletLength:   new Measurement<DistanceUnit>(1.630, DistanceUnit.Inch));

var rifle = new Rifle(
    sight: new Sight(new Measurement<DistanceUnit>(1.5, DistanceUnit.Inch),
                     Measurement<AngularUnit>.ZERO, Measurement<AngularUnit>.ZERO),
    zero:  new ZeroingParameters(new Measurement<DistanceUnit>(100, DistanceUnit.Yard), null, null),
    rifling: new Rifling(new Measurement<DistanceUnit>(7, DistanceUnit.Inch), TwistDirection.Right));

var atmo = new Atmosphere();                       // or (alt, pressure, tempF, humidity01)
var cal  = new TrajectoryCalculator();
var shot = new ShotParameters {
    Step = new Measurement<DistanceUnit>(25, DistanceUnit.Yard),
    MaximumDistance = new Measurement<DistanceUnit>(1500, DistanceUnit.Yard),
};
shot.Apply(cal.CalculateZeroParameters(ammo, atmo, rifle, rifle.Zero));   // note: ammo, ATMO, rifle, zero

TrajectoryPoint[] traj = cal.Calculate(ammo, rifle, atmo, shot,
    new[] { new Wind(new Measurement<VelocityUnit>(10, VelocityUnit.MilesPerHour),
                     new Measurement<AngularUnit>(90, AngularUnit.Degree)) });
```
