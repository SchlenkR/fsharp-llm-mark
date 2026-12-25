module Solution

open Microsoft.FSharp.Core.LanguagePrimitives

/// A two-dimensional vector. Both components carry the very same unit of
/// measure, so a position in nautical miles can never be mixed with a
/// velocity in knots. The unit is supplied by the caller, so the same
/// definition serves miles and kilometres, hours and seconds.
type Vector<[<Measure>] 'u> =
    { X: float<'u>
      Y: float<'u> }

    /// The zero vector: the identity of addition, and the sum of an empty
    /// list of vectors.
    static member Zero: Vector<'u> = { X = 0.0<_>; Y = 0.0<_> }

    /// Adding two vectors. Both must carry the same unit.
    static member inline (+) (a: Vector<'u>, b: Vector<'u>) : Vector<'u> =
        { X = a.X + b.X; Y = a.Y + b.Y }

    /// Subtracting two vectors. Both must carry the same unit.
    static member inline (-) (a: Vector<'u>, b: Vector<'u>) : Vector<'u> =
        { X = a.X - b.X; Y = a.Y - b.Y }

    /// Reversing the direction of a vector.
    static member inline (~-) (a: Vector<'u>) : Vector<'u> =
        { X = -a.X; Y = -a.Y }

    /// Scaling a vector. The factor may carry any unit, or none at all, and
    /// the result carries the product of both units. A velocity (length /
    /// time) multiplied by a duration (time) is therefore a distance
    /// (length), and a distance multiplied by a plain number stays a
    /// distance.
    static member inline (*) (a: Vector<'u>, k: float<'f>) : Vector<'u * 'f> =
        { X = a.X * k; Y = a.Y * k }

    /// The same scaling with the factor in front.
    static member inline (*) (k: float<'f>, a: Vector<'u>) : Vector<'u * 'f> =
        { X = k * a.X; Y = k * a.Y }

/// A ship: a position and a velocity. The unit of the velocity is not free,
/// it follows from the units of length and time, so a position can never be
/// used as the velocity of a ship.
type Ship<[<Measure>] 'l, [<Measure>] 't> =
    { Position: Vector<'l>
      Velocity: Vector<'l / 't> }

/// The outcome of a closest-approach calculation: how long from now the two
/// ships are closest to each other, and how far apart they are at that
/// moment.
type Approach<[<Measure>] 'l, [<Measure>] 't> =
    { After: float<'t>
      Distance: float<'l> }

/// When two ships, each keeping its velocity, are closest to each other.
///
/// The position of the first ship relative to the second is r and their
/// relative velocity is v, so after a time t they are r + v apart. The
/// squared distance is a quadratic in t that is smallest at
/// t = -(r . v) / (v . v).
///
/// Only the future counts. If that time lies in the past, or if the ships
/// move with the same velocity so that they never change their distance,
/// After is zero and Distance is the distance they have right now.
let closestApproach (first: Ship<'l, 't>) (second: Ship<'l, 't>) : Approach<'l, 't> =
    // Position of the first ship relative to the second, and the velocity of
    // the first ship relative to the second.
    let rx = float first.Position.X - float second.Position.X
    let ry = float first.Position.Y - float second.Position.Y
    let vx = float first.Velocity.X - float second.Velocity.X
    let vy = float first.Velocity.Y - float second.Velocity.Y

    let speedSquared = vx * vx + vy * vy
    let closing = rx * vx + ry * vy

    let t =
        if speedSquared > 0.0 then
            let candidate = -closing / speedSquared
            if candidate <= 0.0 then 0.0 else candidate
        else
            0.0

    let dx = rx + vx * t
    let dy = ry + vy * t

    { After = FloatWithMeasure t
      Distance = FloatWithMeasure (sqrt (dx * dx + dy * dy)) }
