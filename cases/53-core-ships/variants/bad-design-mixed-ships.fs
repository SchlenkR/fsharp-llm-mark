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

let closestApproach (first: Ship<'length, 'time>) (second: Ship<'otherLength, 'otherTime>) : Approach<'length, 'time> =
    let x = float second.Position.X - float first.Position.X
    let y = float second.Position.Y - float first.Position.Y
    let vx = float second.Velocity.X - float first.Velocity.X
    let vy = float second.Velocity.Y - float first.Velocity.Y
    let closing = -(x * vx + y * vy)
    let after = if closing > 0.0 then closing / (vx * vx + vy * vy) else 0.0
    let distance = sqrt ((x + vx * after) ** 2.0 + (y + vy * after) ** 2.0)

    { After = LanguagePrimitives.FloatWithMeasure after
      Distance = LanguagePrimitives.FloatWithMeasure distance }
