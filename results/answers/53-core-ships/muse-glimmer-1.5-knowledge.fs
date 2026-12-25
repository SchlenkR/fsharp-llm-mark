module Solution

type Vector<'u> =
    { X: float<'u>
      Y: float<'u> }
    static member Zero : Vector<'u> = { X = 0.0<'u>; Y = 0.0<'u> }

type Ship<'length, 'time> =
    { Position: Vector<'length>
      Velocity: Vector<'length / 'time> }

type Approach<'length, 'time> =
    { After: float<'time>
      Distance: float<'length> }

let inline (+) (a: Vector<'u>) (b: Vector<'u>) : Vector<'u> =
    { X = a.X + b.X; Y = a.Y + b.Y }

let inline (-) (a: Vector<'u>) (b: Vector<'u>) : Vector<'u> =
    { X = a.X - b.X; Y = a.Y - b.Y }

let inline (*) (v: Vector<'u>) (factor: float<'v>) : Vector<'u * 'v> =
    { X = v.X * factor; Y = v.Y * factor }

let closestApproach (a: Ship<'length, 'time>) (b: Ship<'length, 'time>) : Approach<'length, 'time> =
    let r0 = b.Position - a.Position
    let v = b.Velocity - a.Velocity
    let dot = r0.X * v.X + r0.Y * v.Y
    let v2 = v.X * v.X + v.Y * v.Y
    let after =
        if v.X = 0.0<'length / 'time> && v.Y = 0.0<'length / 'time> then
            0.0<'time>
        else
            let t = -dot / v2
            if t < 0.0<'time> then 0.0<'time> else t
    let r = r0 + v * after
    let rawX = r.X / 1.0<'length>
    let rawY = r.Y / 1.0<'length>
    let distance = Math.Sqrt(rawX * rawX + rawY * rawY) * 1.0<'length>
    { After = after; Distance = distance }
