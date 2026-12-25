module Solution

[<Struct>]
type Vector<[<Measure>] 'u> =
    { X: float<'u>
      Y: float<'u> }

    static member Zero: Vector<'u> = { X = 0.0<_>; Y = 0.0<_> }

    static member (+) (a: Vector<'u>, b: Vector<'u>) : Vector<'u> =
        { X = a.X + b.X
          Y = a.Y + b.Y }

    static member (*) (vector: Vector<'u>, factor: float<'v>) : Vector<'u * 'v> =
        { X = vector.X * factor
          Y = vector.Y * factor }

    member vector.LengthSquared: float<'u^2> = vector.X * vector.X + vector.Y * vector.Y

type Ship<[<Measure>] 'l, [<Measure>] 't> =
    { Position: Vector<'l>
      Velocity: Vector<'l / 't> }

type Approach<[<Measure>] 'l, [<Measure>] 't> =
    { After: float<'t>
      Distance: float<'l> }

/// The course of the ship as seen from the observer.
let private seenFrom (observer: Ship<'l, 't>) (ship: Ship<'l, 't>) : Ship<'l, 't> =
    { Position = ship.Position + observer.Position * -1.0
      Velocity = ship.Velocity + observer.Velocity * -1.0 }

let private positionAfter (time: float<'t>) (ship: Ship<'l, 't>) =
    ship.Position + ship.Velocity * time

/// Time at which the ship passes the origin, negative if that was in the past.
let private tryPassing (ship: Ship<'l, 't>) =
    let position, velocity = ship.Position, ship.Velocity

    if velocity = Vector<_>.Zero then
        None
    else
        Some (-(position.X * velocity.X + position.Y * velocity.Y) / velocity.LengthSquared)

let closestApproach (first: Ship<'l, 't>) (second: Ship<'l, 't>) : Approach<'l, 't> =
    let course = second |> seenFrom first

    let after =
        match tryPassing course with
        | Some time -> max 0.0<_> time
        | None -> 0.0<_>

    { After = after
      Distance = sqrt (positionAfter after course).LengthSquared }
