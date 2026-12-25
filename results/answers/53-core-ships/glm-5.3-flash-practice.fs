module Solution

open Microsoft.FSharp.Core.LanguagePrimitives

/// A two-dimensional vector. Both components carry the same unit of measure.
type Vector<[<Measure>] 'u> =
    { X: float<'u>
      Y: float<'u> }

    /// Adds two vectors of the same unit.
    static member (+) (a: Vector<'u>, b: Vector<'u>) : Vector<'u> =
        { X = a.X + b.X; Y = a.Y + b.Y }

    /// Subtracts two vectors of the same unit.
    static member (-) (a: Vector<'u>, b: Vector<'u>) : Vector<'u> =
        { X = a.X - b.X; Y = a.Y - b.Y }

    /// Scales a vector. The factor may carry any unit or none; the result
    /// carries the product of both units, so a velocity times a duration is a
    /// distance.
    static member (*) (v: Vector<'u>, factor: float<'f>) : Vector<'u * 'f> =
        { X = v.X * factor; Y = v.Y * factor }

    /// Scales a vector from the left.
    static member (*) (factor: float<'f>, v: Vector<'u>) : Vector<'f * 'u> =
        { X = factor * v.X; Y = factor * v.Y }

    /// The zero vector, so that List.sum works, also on an empty list.
    static member Zero: Vector<'u> =
        { X = 0.0<_>; Y = 0.0<_> }

/// A ship that keeps its velocity. The unit of the velocity follows from the
/// units of length and time.
type Ship<[<Measure>] 'length, [<Measure>] 'time> =
    { Position: Vector<'length>
      Velocity: Vector<'length / 'time> }

/// The moment of closest approach: the time from now until the ships are
/// closest, and their distance at that moment.
type Approach<[<Measure>] 'length, [<Measure>] 'time> =
    { After: float<'time>
      Distance: float<'length> }

/// The dot product of two vectors; the result carries the product of the units.
let dot (a: Vector<'u>) (b: Vector<'v>) : float<'u * 'v> =
    a.X * b.X + a.Y * b.Y

/// The length of a vector.
let norm (v: Vector<'u>) : float<'u> =
    let x = float v.X
    let y = float v.Y
    FloatWithMeasure (sqrt (x * x + y * y))

/// When two ships that keep their velocity will be closest to each other.
/// The past does not count: if the ships never get closer than they are now,
/// After is zero and Distance is their current distance.
let closestApproach (first: Ship<'length, 'time>) (second: Ship<'length, 'time>) : Approach<'length, 'time> =
    let apart = first.Position - second.Position
    let closing = first.Velocity - second.Velocity
    let closingSpeedSquared = dot closing closing
    if closingSpeedSquared = 0.0<_> then
        { After = 0.0<_>; Distance = norm apart }
    else
        let t = -dot apart closing / closingSpeedSquared
        if t <= 0.0<_> then
            { After = 0.0<_>; Distance = norm apart }
        else
            { After = t; Distance = norm (apart + closing * t) }
