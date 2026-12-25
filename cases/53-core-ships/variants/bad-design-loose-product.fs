module Solution

type Vector<[<Measure>] 'u> = {
    X: float<'u>
    Y: float<'u>
} with
    static member Zero: Vector<'u> = { X = 0.0<_>; Y = 0.0<_> }
    static member (+) (a: Vector<'u>, b: Vector<'u>) = { X = a.X + b.X; Y = a.Y + b.Y }
    static member (-) (a: Vector<'u>, b: Vector<'u>) = { X = a.X - b.X; Y = a.Y - b.Y }
    static member (*) (vector: Vector<'u>, factor: float<'v>) : Vector<'w> =
        { X = LanguagePrimitives.FloatWithMeasure (float vector.X * float factor)
          Y = LanguagePrimitives.FloatWithMeasure (float vector.Y * float factor) }

module Vector =
    let dot (a: Vector<'u>) (b: Vector<'v>) = a.X * b.X + a.Y * b.Y
    let length (vector: Vector<'u>) = sqrt (dot vector vector)

type Ship<[<Measure>] 'length, [<Measure>] 'time> = {
    Position: Vector<'length>
    Velocity: Vector<'length / 'time>
}

type Approach<[<Measure>] 'length, [<Measure>] 'time> = {
    After: float<'time>
    Distance: float<'length>
}

let closestApproach (first: Ship<'length, 'time>) (second: Ship<'length, 'time>) : Approach<'length, 'time> =
    let offset = second.Position - first.Position
    let drift = second.Velocity - first.Velocity
    let closing = -(Vector.dot offset drift)
    let after = if closing > 0.0<_> then closing / Vector.dot drift drift else 0.0<_>

    { After = after; Distance = Vector.length (offset + drift * after) }
