module Solution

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
        { X = 0.0<'u>
          Y = 0.0<'u> }

type Ship<[<Measure>] 'length, [<Measure>] 'time> =
    { Position: Vector<'length>
      Velocity: Vector<'length / 'time> }

type Approach<[<Measure>] 'length, [<Measure>] 'time> =
    { After: float<'time>
      Distance: float<'length> }

let closestApproach
    (first: Ship<'length, 'time>)
    (second: Ship<'length, 'time>)
    : Approach<'length, 'time> =
    let rx = float (first.Position.X) - float (second.Position.X)
    let ry = float (first.Position.Y) - float (second.Position.Y)
    let vx = float (first.Velocity.X) - float (second.Velocity.X)
    let vy = float (first.Velocity.Y) - float (second.Velocity.Y)

    let relativeSpeedSquared = vx * vx + vy * vy
    let projection = rx * vx + ry * vy

    let after =
        if relativeSpeedSquared > 0.0 && projection < 0.0 then
            -projection / relativeSpeedSquared
        else
            0.0

    let dx = rx + vx * after
    let dy = ry + vy * after
    let distance = sqrt (dx * dx + dy * dy)

    { After = after * 1.0<'time>
      Distance = distance * 1.0<'length> }
