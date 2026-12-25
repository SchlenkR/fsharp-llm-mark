module Solution

open Microsoft.FSharp.Core

type Vector<[<Measure>] 'u> =
    { X: float<'u>
      Y: float<'u> }

    static member Zero: Vector<'u> =
        { X = LanguagePrimitives.FloatWithMeasure 0.0
          Y = LanguagePrimitives.FloatWithMeasure 0.0 }

    static member (+) (left: Vector<'u>, right: Vector<'u>) : Vector<'u> =
        { X = Operators.( + ) left.X right.X
          Y = Operators.( + ) left.Y right.Y }

    static member (*) (vector: Vector<'u>, factor: float<'v>) : Vector<'u 'v> =
        { X = Operators.( * ) vector.X factor
          Y = Operators.( * ) vector.Y factor }

type Ship<[<Measure>] 'length, [<Measure>] 'time> =
    { Position: Vector<'length>
      Velocity: Vector<'length / 'time> }

type Approach<[<Measure>] 'length, [<Measure>] 'time> =
    { After: float<'time>
      Distance: float<'length> }

let closestApproach (first: Ship<'length, 'time>) (second: Ship<'length, 'time>) : Approach<'length, 'time> =
    let px = float (Operators.( - ) second.Position.X first.Position.X)
    let py = float (Operators.( - ) second.Position.Y first.Position.Y)
    let vx = float (Operators.( - ) second.Velocity.X first.Velocity.X)
    let vy = float (Operators.( - ) second.Velocity.Y first.Velocity.Y)
    let speedSquared = Operators.( + ) (Operators.( * ) vx vx) (Operators.( * ) vy vy)
    let dot = Operators.( + ) (Operators.( * ) px vx) (Operators.( * ) py vy)
    let after =
        if speedSquared > 0.0 then
            max 0.0 (Operators.( / ) (0.0 - dot) speedSquared)
        else
            0.0
    let x = Operators.( + ) px (Operators.( * ) vx after)
    let y = Operators.( + ) py (Operators.( * ) vy after)
    let distance = sqrt (Operators.( + ) (Operators.( * ) x x) (Operators.( * ) y y))
    { After = LanguagePrimitives.FloatWithMeasure after
      Distance = LanguagePrimitives.FloatWithMeasure distance }
