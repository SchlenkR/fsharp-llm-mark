module Solution

open Microsoft.FSharp.Core

type Vector<[<Measure>] 'u> =
    { X: float<'u>
      Y: float<'u> }

    static member Zero : Vector<'u> =
        { X = 0.0<_>; Y = 0.0<_> }

    static member (+) (left: Vector<'u>, right: Vector<'u>) : Vector<'u> =
        { X = left.X + right.X; Y = left.Y + right.Y }

    static member (-) (left: Vector<'u>, right: Vector<'u>) : Vector<'u> =
        { X = left.X - right.X; Y = left.Y - right.Y }

    static member (~-) (v: Vector<'u>) : Vector<'u> =
        { X = -v.X; Y = -v.Y }

    static member (*) (v: Vector<'u>, factor: float<'v>) : Vector<'u * 'v> =
        { X = v.X * factor; Y = v.Y * factor }

    static member (*) (factor: float<'v>, v: Vector<'u>) : Vector<'u * 'v> =
        v * factor

type Ship<[<Measure>] 'length, [<Measure>] 'time> =
    { Position: Vector<'length>
      Velocity: Vector<'length / 'time> }

type Approach<[<Measure>] 'length, [<Measure>] 'time> =
    { After: float<'time>
      Distance: float<'length> }

let closestApproach (first: Ship<'length, 'time>) (second: Ship<'length, 'time>) : Approach<'length, 'time> =
    let dx = float (first.Position.X - second.Position.X)
    let dy = float (first.Position.Y - second.Position.Y)
    let vx = float (first.Velocity.X - second.Velocity.X)
    let vy = float (first.Velocity.Y - second.Velocity.Y)

    let rScale = max (abs dx) (abs dy)
    let vScale = max (abs vx) (abs vy)

    if rScale = 0.0 then
        { After = LanguagePrimitives.FloatWithMeasure 0.0
          Distance = LanguagePrimitives.FloatWithMeasure 0.0 }
    else
        let rx = dx / rScale
        let ry = dy / rScale

        let currentDistance =
            LanguagePrimitives.FloatWithMeasure (rScale * sqrt (rx * rx + ry * ry))

        if vScale = 0.0 then
            { After = LanguagePrimitives.FloatWithMeasure 0.0
              Distance = currentDistance }
        else
            let ux = vx / vScale
            let uy = vy / vScale
            let denom = ux * ux + uy * uy
            let dot = rx * ux + ry * uy
            let t = -(rScale / vScale) * (dot / denom)

            if t <= 0.0 then
                { After = LanguagePrimitives.FloatWithMeasure 0.0
                  Distance = currentDistance }
            else
                let k = -dot / denom
                let sep =
                    rScale * sqrt (max 0.0 ((rx + k * ux) * (rx + k * ux) + (ry + k * uy) * (ry + k * uy)))

                { After = LanguagePrimitives.FloatWithMeasure t
                  Distance = LanguagePrimitives.FloatWithMeasure sep }
