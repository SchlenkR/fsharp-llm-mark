module Solution

type Vector<[<Measure>] 'u> =
    { X: float<'u>
      Y: float<'u> }

    static member (+) (a: Vector<'u>, b: Vector<'u>) : Vector<'u> =
        { X = a.X + b.X
          Y = a.Y + b.Y }

    static member (-) (a: Vector<'u>, b: Vector<'u>) : Vector<'u> =
        { X = a.X - b.X
          Y = a.Y - b.Y }

    static member (~-) (a: Vector<'u>) : Vector<'u> =
        { X = -a.X
          Y = -a.Y }

    static member (*) (v: Vector<'u>, factor: float<'v>) : Vector<'u * 'v> =
        { X = v.X * factor
          Y = v.Y * factor }

    static member (*) (factor: float<'v>, v: Vector<'u>) : Vector<'u * 'v> =
        { X = factor * v.X
          Y = factor * v.Y }

    static member Zero : Vector<'u> =
        { X = Microsoft.FSharp.Core.LanguagePrimitives.FloatWithMeasure 0.0
          Y = Microsoft.FSharp.Core.LanguagePrimitives.FloatWithMeasure 0.0 }

type Ship<[<Measure>] 'length, [<Measure>] 'time> =
    { Position: Vector<'length>
      Velocity: Vector<'length / 'time> }

type Approach<[<Measure>] 'length, [<Measure>] 'time> =
    { After: float<'time>
      Distance: float<'length> }

let closestApproach<[<Measure>] 'length, [<Measure>] 'time> (first: Ship<'length, 'time>) (second: Ship<'length, 'time>) : Approach<'length, 'time> =
    let px = float second.Position.X - float first.Position.X
    let py = float second.Position.Y - float first.Position.Y
    let vx = float second.Velocity.X - float first.Velocity.X
    let vy = float second.Velocity.Y - float first.Velocity.Y

    // Scale position and velocity by a common factor so that the
    // dot products below neither overflow nor underflow. The
    // optimal time is unchanged by this common scaling.
    let scale = max (max (abs px) (abs py)) (max (abs vx) (abs vy))

    let t =
        if scale = 0.0 || System.Double.IsNaN scale then
            0.0
        else
            let pxs = px / scale
            let pys = py / scale
            let vxs = vx / scale
            let vys = vy / scale
            let vv = vxs * vxs + vys * vys
            if vv = 0.0 then
                0.0
            else
                let tStar = -(pxs * vxs + pys * vys) / vv
                if tStar <= 0.0 then 0.0 else tStar

    let dx = px + vx * t
    let dy = py + vy * t
    let m = max (abs dx) (abs dy)
    let distance =
        if m = 0.0 then
            0.0
        else
            let xs = dx / m
            let ys = dy / m
            m * sqrt (xs * xs + ys * ys)

    { After = Microsoft.FSharp.Core.LanguagePrimitives.FloatWithMeasure t
      Distance = Microsoft.FSharp.Core.LanguagePrimitives.FloatWithMeasure distance }
