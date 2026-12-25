module Solution

type Vector<'u> =
    { X: float<'u>
      Y: float<'u> }
    static member Zero: Vector<'u> = { X = 0.0<'u>; Y = 0.0<'u> }
    static member One: Vector<'u> = { X = 1.0<'u>; Y = 1.0<'u> }
    static member (+) (a: Vector<'u>, b: Vector<'u>) : Vector<'u> =
        { X = a.X + b.X; Y = a.Y + b.Y }
    static member (-) (a: Vector<'u>, b: Vector<'u>) : Vector<'u> =
        { X = a.X - b.X; Y = a.Y - b.Y }
    static member (*) (v: Vector<'u>, k: float<'w>) : Vector<'u * 'w> =
        { X = v.X * k; Y = v.Y * k }
    static member (*) (v: Vector<'u>, k: float) : Vector<'u> =
        { X = v.X * k; Y = v.Y * k }

type Ship<'l, 't> =
    { Position: Vector<'l>
      Velocity: Vector<'l / 't> }

type Approach<'l, 't> =
    { After: float<'t>
      Distance: float<'l> }

let inline magnitude (v: Vector<'u>) : float<'u> =
    sqrt (v.X * v.X + v.Y * v.Y)

let closestApproach (a: Ship<'l, 't>) (b: Ship<'l, 't>) : Approach<'l, 't> =
    let dp = b.Position - a.Position
    let dv = b.Velocity - a.Velocity
    if dv.X = 0.0<'l / 't> && dv.Y = 0.0<'l / 't> then
        { After = 0.0<'t>; Distance = magnitude dp }
    else
        let dvSq = dv.X * dv.X + dv.Y * dv.Y
        let dot = dp.X * dv.X + dp.Y * dv.Y
        let tStar = -dot / dvSq
        if tStar <= 0.0<'t> then
            { After = 0.0<'t>; Distance = magnitude dp }
        else
            let p = dp + dv * tStar
            { After = tStar; Distance = magnitude p }
