module Solution

type Vector<[<Measure>] 'u> =
    { X: float<'u>; Y: float<'u> }
    static member (+) (a: Vector<'u>, b: Vector<'u>) : Vector<'u> =
        { X = a.X + b.X; Y = a.Y + b.Y }
    static member (-) (a: Vector<'u>, b: Vector<'u>) : Vector<'u> =
        { X = a.X - b.X; Y = a.Y - b.Y }
    static member Zero : Vector<'u> =
        { X = LanguagePrimitives.FloatWithMeasure 0.0
          Y = LanguagePrimitives.FloatWithMeasure 0.0 }
    static member (*) (v: Vector<'u>, factor: float<'v>) : Vector<'u * 'v> =
        { X = v.X * factor; Y = v.Y * factor }
    static member (*) (factor: float<'v>, v: Vector<'u>) : Vector<'v * 'u> =
        { X = factor * v.X; Y = factor * v.Y }

type Ship<[<Measure>] 'length, [<Measure>] 'time> =
    { Position: Vector<'length>
      Velocity: Vector<'length / 'time> }

type Approach<[<Measure>] 'length, [<Measure>] 'time> =
    { After: float<'time>
      Distance: float<'length> }

let closestApproach (first: Ship<'length, 'time>) (second: Ship<'length, 'time>) : Approach<'length, 'time> =
    let r = first.Position - second.Position
    let v = first.Velocity - second.Velocity
    let rv = r.X * v.X + r.Y * v.Y
    let vv = v.X * v.X + v.Y * v.Y
    let zeroVv : float<'length^2 / 'time^2> = LanguagePrimitives.FloatWithMeasure 0.0
    let zeroTime : float<'time> = LanguagePrimitives.FloatWithMeasure 0.0
    let t =
        if vv = zeroVv then
            zeroTime
        else
            let candidate = -(rv / vv)
            if candidate < zeroTime then zeroTime else candidate
    let closest = r + v * t
    let distSq = closest.X * closest.X + closest.Y * closest.Y
    let dist : float<'length> = LanguagePrimitives.FloatWithMeasure (sqrt (float distSq))
    { After = t; Distance = dist }
