module Solution

type Vector<[<Measure>] 'u> = {
    X: float<'u>
    Y: float<'u>
} with
    static member Zero: Vector<'u> = { X = 0.0<_>; Y = 0.0<_> }
    static member (+) (a: Vector<'u>, b: Vector<'u>) = { X = a.X + b.X; Y = a.Y + b.Y }
    static member (-) (a: Vector<'u>, b: Vector<'u>) = { X = a.X - b.X; Y = a.Y - b.Y }
    static member (*) (vector: Vector<'u>, factor: float<'v>) = { X = vector.X * factor; Y = vector.Y * factor }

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
    let speedSquared = Vector.dot drift drift
    let after = if float speedSquared < 1e-12 then 0.0<_> else max 0.0<_> (closing / speedSquared)

    { After = after; Distance = Vector.length (offset + drift * after) }
