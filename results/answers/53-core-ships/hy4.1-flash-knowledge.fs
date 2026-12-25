module Solution

type Vector<[<Measure>] 'u> =
    { X: float<'u>
      Y: float<'u> }

    static member Zero: Vector<'u> =
        { X = 0.0<'u>; Y = 0.0<'u> }

    static member (+) (left: Vector<'u>, right: Vector<'u>) : Vector<'u> =
        { X = left.X + right.X
          Y = left.Y + right.Y }

    static member (-) (left: Vector<'u>, right: Vector<'u>) : Vector<'u> =
        { X = left.X - right.X
          Y = left.Y - right.Y }

    static member (*) (v: Vector<'u>, factor: float<'f>) : Vector<'u * 'f> =
        { X = v.X * factor
          Y = v.Y * factor }

type Ship<[<Measure>] 'length, [<Measure>] 'time> =
    { Position: Vector<'length>
      Velocity: Vector<'length / 'time> }

type Approach<[<Measure>] 'length, [<Measure>] 'time> =
    { After: float<'time>
      Distance: float<'length> }

let inline dot (left: Vector<'u>) (right: Vector<'v>) : float<'u * 'v> =
    left.X * right.X + left.Y * right.Y

let inline magnitude (v: Vector<'u>) : float<'u> =
    LanguagePrimitives.FloatWithMeasure<'u> (sqrt (float (dot v v)))

let closestApproach (first: Ship<'length, 'time>) (second: Ship<'length, 'time>) : Approach<'length, 'time> =
    let relativePosition = second.Position - first.Position
    let relativeVelocity = second.Velocity - first.Velocity
    let denominator = dot relativeVelocity relativeVelocity

    let after =
        if denominator <= 0.0 then
            0.0<'time>
        else
            let numerator = dot relativePosition relativeVelocity
            let rawTime: float<'time> = (-numerator) / denominator
            if rawTime <= 0.0 then 0.0<'time> else rawTime

    let closestVector = relativePosition + relativeVelocity * after
    { After = after
      Distance = magnitude closestVector }
