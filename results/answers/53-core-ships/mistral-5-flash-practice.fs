module Solution

open System
open Microsoft.FSharp.Core

/// A two-dimensional vector whose components share the same unit.
type Vector<[<Measure>] 'u> =
    { X: float<'u>
      Y: float<'u> }

    static member (+) (left: Vector<'u>, right: Vector<'u>) : Vector<'u> =
        { X = left.X + right.X
          Y = left.Y + right.Y }

    static member (*) (vector: Vector<'u>, factor: float<'v>) =
        { X = vector.X * factor
          Y = vector.Y * factor }

    static member Zero : Vector<'u> =
        { X = LanguagePrimitives.FloatWithMeasure 0.0
          Y = LanguagePrimitives.FloatWithMeasure 0.0 }

/// A ship's current position and constant velocity.
type Ship<[<Measure>] 'length, [<Measure>] 'time> =
    { Position: Vector<'length>
      Velocity: Vector<'length / 'time> }

/// The first future time of closest approach and the distance at that time.
type Approach<[<Measure>] 'length, [<Measure>] 'time> =
    { After: float<'time>
      Distance: float<'length> }

/// Finds the closest approach at the current time or in the future.
let closestApproach
    (first: Ship<'length, 'time>)
    (second: Ship<'length, 'time>)
    : Approach<'length, 'time> =

    // Work with the second ship relative to the first.  Keeping these
    // quantities dimensioned makes the time and distance units explicit.
    let px = second.Position.X - first.Position.X
    let py = second.Position.Y - first.Position.Y
    let vx = second.Velocity.X - first.Velocity.X
    let vy = second.Velocity.Y - first.Velocity.Y

    let currentDistance : float<'length> =
        px * px + py * py
        |> float
        |> sqrt
        |> LanguagePrimitives.FloatWithMeasure

    let speedSquared = vx * vx + vy * vy

    if speedSquared = LanguagePrimitives.FloatWithMeasure 0.0 then
        { After = LanguagePrimitives.FloatWithMeasure 0.0
          Distance = currentDistance }
    else
        let after = -(px * vx + py * vy) / speedSquared

        if after <= LanguagePrimitives.FloatWithMeasure 0.0 then
            { After = LanguagePrimitives.FloatWithMeasure 0.0
              Distance = currentDistance }
        else
            let x = px + vx * after
            let y = py + vy * after

            let distance : float<'length> =
                x * x + y * y
                |> float
                |> sqrt
                |> LanguagePrimitives.FloatWithMeasure

            { After = after
              Distance = distance }
