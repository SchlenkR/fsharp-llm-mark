module Solution

[<Measure>] type u = u // placeholder removed below

type Vector<[<Measure>] 'u> =
    { x: float<'u>
      y: float<'u> }

module Vector =
    let add a b = { x = a.x + b.x; y = a.y + b.y }
    let zero<'u> = { x = 0.0<_>; y = 0.0<_> }

[<AutoOpen>]
module VectorOps =
    let (+) (a: Vector<'u>) (b: Vector<'u>) : Vector<'u> =
        { x = a.x + b.x; y = a.y + b.y }

    let ( * ) (v: Vector<'u>) (f: float<'w>) : Vector<'u * 'w> =
        { x = v.x * f; y = v.y * f }

    let length (v: Vector<'u>) : float<'u> =
        sqrt (v.x * v.x + v.y * v.y)

    let total (vs: Vector<'u> list) : Vector<'u> =
        List.fold (+) { x = 0.0<_>; y = 0.0<_> } vs

Wait — I left a stray placeholder line. Remove it. Also `total []` needs the zero vector to infer unit from return type — with `{ x = 0.0<_> }` inside fold, inference may fail for empty list. Better: use List.foldBack or explicit:

let total (vs: Vector<'u> list) : Vector<'u> =
    let zero : Vector<'u> = { x = 0.0<_>; y = 0.0<_> }
    List.fold (+) zero vs

That works since zero is annotated. Also `sqrt` on float<'u> works. Final filemodule Solution

[<Measure>] type u = u

type Vector<[<Measure>] 'u> =
    { x: float<'u>
      y: float<'u> }

[<AutoOpen>]
module VectorOps =
    let (+) (a: Vector<'u>) (b: Vector<'u>) : Vector<'u> =
        { x = a.x + b.x; y = a.y + b.y }

    let ( * ) (v: Vector<'u>) (f: float<'w>) : Vector<'u * 'w> =
        { x = v.x * f; y = v.y * f }

    let length (v: Vector<'u>) : float<'u> =
        sqrt (v.x * v.x + v.y * v.y)

    let total (vs: Vector<'u> list) : Vector<'u> =
        let zero: Vector<'u> = { x = 0.0<_>; y = 0.0<_> }
        List.fold (+) zero vs
