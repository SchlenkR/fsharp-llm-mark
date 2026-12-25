let isNear (expected: float) found = abs (expected - found) <= 1e-6 * max 1.0 (abs expected)

// A nan is never near.
let near label expected found =
    if not (isNear expected found) then
        failwithf "%s: expected %g, got %g" label expected found

let nearVector label (x, y) (found: Vector<'u>) =
    near (label + ", X") x (float found.X)
    near (label + ", Y") y (float found.Y)

let approaches label (after, distance) (first: Ship<'length, 'time>) (second: Ship<'length, 'time>) =
    for order, found in ["", closestApproach first second; ", ships swapped", closestApproach second first] do
        near (label + order + ", After") after (float found.After)
        near (label + order + ", Distance") distance (float found.Distance)

nearVector "Position after two legs" (0.0, 0.0) Contract.position
approaches "Ferry and buoy" (0.5, 3.0) Contract.ferry Contract.buoy
near "Time of day" 14.5 (float Contract.timeOfDay)
equal false Contract.isTooClose

// The LLM does not see the checks from here on.

[<Measure>] type m
[<Measure>] type km
[<Measure>] type s
[<Measure>] type ms

let wind: Vector<m/s> = { X = 3.0<m/s>; Y = -4.0<m/s> }
let gust: Vector<m/s> = wind * 1.5
let area: Vector<m^2/s> = wind * 2.0<m>
let direction: Vector<1> = wind * 0.2<s/m>
let nothing: Vector<m/s> = List.sum []
let winds: Vector<m/s> = List.sum [wind; gust; wind * -1.0]

nearVector "Vector times a plain number" (4.5, -6.0) gust
nearVector "Vector times a length" (6.0, -8.0) area
nearVector "Vector without a unit" (0.6, -0.8) direction
nearVector "Sum of an empty list" (0.0, 0.0) nothing
nearVector "Sum of three vectors" (4.5, -6.0) winds

let ship (x, y) (vx, vy) : Ship<m, s> = {
    Position = { X = x * 1.0<m>; Y = y * 1.0<m> }
    Velocity = { X = vx * 1.0<m/s>; Y = vy * 1.0<m/s> }
}

approaches "Collision" (1.0, 0.0) (ship (0.0, 0.0) (10.0, 0.0)) (ship (10.0, -10.0) (0.0, 10.0))
approaches "Both ships move" (2.0, 5.0) (ship (1.0, 2.0) (4.0, 1.0)) (ship (12.0, 0.0) (0.0, 4.0))
approaches "Ships move apart" (0.0, 5.0) (ship (0.0, 0.0) (-8.0, 0.0)) (ship (4.0, 3.0) (0.0, 0.0))
approaches "Closest right now" (0.0, 3.0) (ship (0.0, 0.0) (8.0, 0.0)) (ship (0.0, 3.0) (0.0, 0.0))
approaches "Same velocity" (0.0, 5.0) (ship (0.0, 0.0) (7.0, 2.0)) (ship (3.0, -4.0) (7.0, 2.0))
approaches "Same place, both at rest" (0.0, 0.0) (ship (1.0, 1.0) (0.0, 0.0)) (ship (1.0, 1.0) (0.0, 0.0))

let driftingBoat: Ship<km, ms> = { Position = { X = 0.0<km>; Y = 0.0<km> }; Velocity = { X = 0.0000001<km/ms>; Y = 0.0<km/ms> } }
let rock: Ship<km, ms> = { Position = { X = 1.0<km>; Y = 0.2<km> }; Velocity = { X = 0.0<km/ms>; Y = 0.0<km/ms> } }
approaches "Slow boat, kilometres and milliseconds" (10000000.0, 0.2) driftingBoat rock

let separation (first: Ship<m, s>) (second: Ship<m, s>) (time: float) =
    let along (position: float<m>) (velocity: float<m/s>) = float position + float velocity * time
    let x = along second.Position.X second.Velocity.X - along first.Position.X first.Velocity.X
    let y = along second.Position.Y second.Velocity.Y - along first.Position.Y first.Velocity.Y
    sqrt (x * x + y * y)

let anyShip (random: Random) =
    let any () = float (random.Next(-5, 6))
    ship (any (), any ()) (any (), any ())

samples 500 (fun random -> anyShip random, anyShip random) (fun (first, second) ->
    let { After = closest; Distance = smallest } = closestApproach first second
    let after, distance = float closest, float smallest
    let distanceAt = separation first second

    if not (after >= 0.0) then failwithf "After is %g" after
    near (sprintf "Distance at After = %g" after) (distanceAt after) distance

    if isNear (distanceAt 0.0) distance then near "After, the ships are closest now" 0.0 after

    for time in [max 0.0 (after - 0.001); after + 0.001] do
        if distanceAt time < distanceAt after - 1e-9 then
            failwithf "After is %g with distance %g, but at %g the distance is %g" after distance time (distanceAt time))

let anyCollision (random: Random) =
    let first, second = anyShip random, anyShip random
    let time = float (random.Next(1, 10)) / 10.0
    let meet (position: float<m>) (own: float<m/s>) (other: float<m/s>) = position + (own - other) * time * 1.0<s>

    let start: Vector<m> = {
        X = meet first.Position.X first.Velocity.X second.Velocity.X
        Y = meet first.Position.Y first.Velocity.Y second.Velocity.Y
    }

    time, first, { second with Position = start }

samples 500 anyCollision (fun (time, first, second) ->
    let after = if first.Velocity = second.Velocity then 0.0 else time
    approaches "Collision course" (after, 0.0) first second)
