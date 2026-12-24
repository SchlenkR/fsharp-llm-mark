module Solution

type Vector<[<Measure>] 'u> =
    { x: float<'u>
      y: float<'u> }

    static member (+) (a: Vector<'u>, b: Vector<'u>) : Vector<'u> =
        { x = a.x + b.x; y = a.y + b.y }

    static member (*) (v: Vector<'u>, f: float<'w>) : Vector<'u * 'w> =
        { x = v.x * f; y = v.y * f }

let length (v: Vector<'u>) : float<'u> =
    sqrt (v.x * v.x + v.y * v.y)

let total (vs: Vector<'u> list) : Vector<'u> =
    List.fold (fun acc v -> acc + v) { x = 0.0<_>; y = 0.0<_> } vs
