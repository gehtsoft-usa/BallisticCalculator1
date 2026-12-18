# Known defects

Open defects found while using the library from its consumers. Fix, add a test, then move the entry to
"Fixed" with the release that carries it.

## Open

(none)

## Fixed

### 2. `Sight` (hence `Rifle`) cannot be deserialized from JSON (found and fixed 2026-12-17, ships in 1.1.14)

**Where:** `BallisticCalculator/Data/Sight.cs`, the parameterized constructor was marked `[JsonConstructor]`.

**Symptom:** `JsonSerializer.Deserialize<Sight>` / `<Rifle>` throws `InvalidOperationException` ("Each
parameter in the deserialization constructor ... must bind to an object property"). The constructor takes
`Measurement<AngularUnit>` clicks while the properties are `Measurement<AngularUnit>?`, and System.Text.Json
binds by name **and** type. Verified on the published 1.1.13 package; every other data class round-trips.

**Fix:** the attribute is removed, so JSON goes through the default constructor and the setters; the public
constructor is unchanged. Test: `TurretScaleTest.Rifle_JsonRoundTrip`.

### 1. `MilDotReticle` declares BDC points only below the centre (found 2026-11-04, fixed 2026-12-14, ships in 1.1.14 — not yet published)

**Issue:** https://github.com/gehtsoft-usa/BallisticCalculator1/issues/50

**Where:** `BallisticCalculator/Reticle/MilDotReticle.cs`, the BDC loop at the end of the constructor:

```csharp
for (int i = -1; i >= -4; i--)
    BulletDropCompensator.Add(new ReticleBulletDropCompensatorPoint() { Position = new ReticlePosition(0, i, AngularUnit.MRad), ... });
```

**Symptom:** a near-range ("near BDC") overlay can never label anything **above** the crosshair. With a long
zero the bullet rises above the line of sight between the near zero and the far zero — e.g. a .308 175 gr
at 2600 ft/s, 3 in sight height, 300 yd zero is **+1.18 mrad at 100 yd** — so the upper dots (+1 … +4 mrad)
should carry two ranges each (where the bullet climbs through that hold and where it comes back down, ~60 and
~170 yd for +1 mrad). Only the below-centre dots get labels (in that case 22, 18, 15, 12 yd — inside the near
zero, where the bullet is still under the sight line).

**Found by:** Ballistic Calculator 2 (Avalonia), Reticle view → Mil-Dot → Near BDC, while preparing demo
video episode 7. The consumer's mapping (`TrajectoryToReticleCalculator.UpdatePoints`) already handles holds
of either sign; only the reticle definition lacks the points.

**Fix:** declare BDC points for the upper dots too (`i = 1 … 4`, and keep `-1 … -4`), with the same
`TextOffset` / `TextHeight`. Check that a far-BDC overlay is unaffected (upper points never match a hold past
the zero for a normal load) and add a test: Mil-Dot + a long zero → a near BDC point exists at +1 mrad.

**Also check:** the shipped `.reticle` files that model a Mil-Dot or a symmetric grid, for the same
below-centre-only BDC pattern.

**Workaround in the video:** episode 7 shows Near BDC only for the very short ranges below the centre; it is
recorded as is and the library is fixed afterwards.

**Resolution:** `MilDotReticle` and `data/reticle/mildot.reticle` now declare BDC points at -1 … -4 **and**
+1 … +4 mrad (lower points first, so their old indexes are kept). Two bugs in the library's own near-BDC
path (`ReticleDrawController.CalculateBdc`, `closeBdc = true`) surfaced while testing and were fixed too:
`previousPoint` was never seeded, so a near BDC produced **no labels at all**; and the muzzle row
(`DropAdjustment` 0 at distance 0) faked a crossing of every lower point at the first step. A point crossed
more than once now gets **one** label with all ranges in trajectory order, `60/170`, instead of two labels
drawn on top of each other (decided with the user). Tests:
`BallisticCalculator.Test/Reticle/MilDotReticleTest.cs` (object and file both carry the eight points, the
file matches the object, near BDC labels +1 mrad twice for the .308 300 yd case, far BDC never labels an
upper dot). The test project embeds `data/reticle/mildot.reticle` to compare it with the object.

The reticle-designer skill example `SKILL/SKILLS/reticle-designer/assets/mildot-mrad.reticle` got the same
upper points. **Issue #50 stays open until the fixed package is republished.**
