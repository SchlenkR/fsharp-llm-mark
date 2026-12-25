module Solution

type Vector<[<Measure>] 'u> =
    { X: float<'u>
      Y: float<'u> }
    static member Zero : Vector<'u> =
        { X = 0.0<_>; Y = 0.0<_> }
    static member (+) (a: Vector<'u>, b: Vector<'u>) : Vector<'u> =
        { X = a.X + b.X; Y = a.Y + b.Y }
    static member (-) (a: Vector<'u>, b: Vector<'u>) : Vector<'u> =
        { X = a.X - b.X; Y = a.Y - b.Y }
    static member (*) (v: Vector<'u>, factor: float<'v>) : Vector<'u * 'v> =
        { X = v.X * factor; Y = v.Y * factor }

type Ship<[<Measure>] 'L, [<Measure>] 'T> =
    { Position: Vector<'L>
      Velocity: Vector<'L / 'T> }

type Approach<[<Measure>] 'L, [<Measure>] 'T> =
    { After: float<'T>
      Distance: float<'L> }

let closestApproach (ship1: Ship<'L, 'T>) (ship2: Ship<'L, 'T>) : Approach<'L, 'T> =
    let r = ship2.Position - ship1.Position
    let w = ship2.Velocity - ship1.Velocity
    let dotRW = r.X * w.X + r.Y * w.Y
    let dotWW = w.X * w.X + w.Y * w.Y
    let distanceOf (v: Vector<'L>) : float<'L> =
        let sq = v.X * v.X + v.Y * v.Y
        LanguagePrimitives.FloatWithMeasure<'L> (System.Math.Sqrt (float sq))
    let currentDistance = distanceOf r
    if dotWW = 0.0<_> then
        { After = 0.0<_>; Distance = currentDistance }
    else
        let t = -dotRW / dotWW
        if t <= 0.0<_> then
            { After = 0.0<_>; Distance = currentDistance }
        else
            let closest = r + w * t
            { After = t; Distance = distanceOf closest }
