module Solution

type Vector<[<Measure>] 'u> =
    { X: float<'u>
      Y: float<'u> }
    static member Zero: Vector<'u> =
        { X = 0.0<'u>; Y = 0.0<'u> }
    static member (+) (left: Vector<'u>, right: Vector<'u>) : Vector<'u> =
        { X = left.X + right.X; Y = left.Y + right.Y }

type Ship<[<Measure>] 'length, [<Measure>] 'time> =
    { Position: Vector<'length>
      Velocity: Vector<'length / 'time> }

type Approach<[<Measure>] 'length, [<Measure>] 'time> =
    { After: float<'time>
      Distance: float<'length> }

let inline (*) (vector: Vector<'u>) (factor: float<'f>) : Vector<'u * 'f> =
    { X = vector.X * factor; Y = vector.Y * factor }

let inline closestApproach (first: Ship<'length, 'time>) (second: Ship<'length, 'time>) : Approach<'length, 'time> =
    let lengthUnit = 1.0<'length>
    let timeUnit = 1.0<'time>
    let velocityUnit = lengthUnit / timeUnit

    let rx: float = (second.Position.X - first.Position.X) / lengthUnit
    let ry: float = (second.Position.Y - first.Position.Y) / lengthUnit
    let vx: float = (second.Velocity.X - first.Velocity.X) / velocityUnit
    let vy: float = (second.Velocity.Y - first.Velocity.Y) / velocityUnit

    let currentDistance = System.Math.Sqrt (rx * rx + ry * ry)
    let speedSquared = vx * vx + vy * vy
    let mutable after = 0.0
    let mutable distance = currentDistance

    if speedSquared > 0.0 then
        let candidate = -(rx * vx + ry * vy) / speedSquared
        if candidate > 0.0 then
            after <- candidate
            let x = rx + vx * candidate
            let y = ry + vy * candidate
            distance <- System.Math.Sqrt (x * x + y * y)

    { After = after * timeUnit; Distance = distance * lengthUnit }
