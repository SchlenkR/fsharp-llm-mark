module Contract

open Solution

[<Measure>] type nmi
[<Measure>] type h
[<Measure>] type kn = nmi / h

let cable: float<nmi> = 0.1<nmi>

// Dead reckoning: velocity and duration of each leg since the last fix.
let legs: (Vector<kn> * float<h>) list = [
    { X = 8.0<kn>; Y = 0.0<kn> }, 0.5<h>
    { X = 6.0<kn>; Y = -2.0<kn> }, 1.0<h>
]

let lastFix: Vector<nmi> = { X = -10.0<nmi>; Y = 2.0<nmi> }
let position: Vector<nmi> = lastFix + (legs |> List.sumBy (fun (velocity, duration) -> velocity * duration))

let ferry: Ship<nmi, h> = { Position = position; Velocity = { X = 8.0<kn>; Y = 0.0<kn> } }
let buoy: Ship<nmi, h> = { Position = { X = 4.0<nmi>; Y = 3.0<nmi> }; Velocity = { X = 0.0<kn>; Y = 0.0<kn> } }

let approach: Approach<nmi, h> = closestApproach ferry buoy
let timeOfDay: float<h> = 14.0<h> + approach.After
let isTooClose: bool = approach.Distance < 5.0 * cable
