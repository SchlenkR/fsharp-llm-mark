module Solution

/// A two-dimensional vector whose components carry a unit of measure.
type Vector<[<Measure>] 'u> =
    { X: float<'u>
      Y: float<'u> }

    /// Adds two vectors of the same unit.
    static member (+) (a: Vector<'u>, b: Vector<'u>) : Vector<'u> =
        { X = a.X + b.X; Y = a.Y + b.Y }

    /// Subtracts two vectors of the same unit.
    static member (-) (a: Vector<'u>, b: Vector<'u>) : Vector<'u> =
        { X = a.X - b.X; Y = a.Y - b.Y }

    /// Scales a vector by a factor carrying any unit, or none at all.
    static member (*) (a: Vector<'u>, factor: float<'v>) : Vector<'u * 'v> =
        { X = a.X * factor; Y = a.Y * factor }

    /// Scales a vector by a factor carrying any unit, or none at all.
    static member (*) (factor: float<'v>, a: Vector<'u>) : Vector<'u * 'v> =
        { X = factor * a.X; Y = factor * a.Y }

    /// The zero vector, so that List.sum works on vectors, including empty lists.
    static member Zero: Vector<'u> = { X = 0.0<_>; Y = 0.0<_> }

/// A ship that keeps moving with a constant velocity.
type Ship<[<Measure>] 'L, [<Measure>] 'T> =
    { Position: Vector<'L>
      Velocity: Vector<'L/'T> }

/// The moment at which two ships come closest, and their distance at that moment.
type Approach<[<Measure>] 'L, [<Measure>] 'T> =
    { After: float<'T>
      Distance: float<'L> }

/// Computes when two ships moving at constant velocity come closest to each other.
/// If they never get closer than they are now, the closest approach is now.
let closestApproach (shipA: Ship<'L, 'T>) (shipB: Ship<'L, 'T>) : Approach<'L, 'T> =
    let offset = shipB.Position - shipA.Position
    let closing = shipB.Velocity - shipA.Velocity
    let currentDistance = sqrt (offset.X * offset.X + offset.Y * offset.Y)
    let speedSquared = closing.X * closing.X + closing.Y * closing.Y
    let closingRate = offset.X * closing.X + offset.Y * closing.Y
    if speedSquared = 0.0<_> || closingRate >= 0.0<_> then
        { After = 0.0<_>; Distance = currentDistance }
    else
        let after: float<'T> = (-closingRate) / speedSquared
        let nearest: Vector<'L> = offset + closing * after
        { After = after; Distance = sqrt (nearest.X * nearest.X + nearest.Y * nearest.Y) }
