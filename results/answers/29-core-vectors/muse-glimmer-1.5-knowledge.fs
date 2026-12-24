module Solution

type Vector<'u> =
    { x: float<'u>
      y: float<'u> }
    static member (+) (a: Vector<'u>, b: Vector<'u>) : Vector<'u> =
        { x = a.x + b.x
          y = a.y + b.y }
    static member (*) (v: Vector<'u>, factor: float<'v>) : Vector<'u * 'v> =
        { x = v.x * factor
          y = v.y * factor }

let length (v: Vector<'u>) : float<'u> =
    sqrt (v.x * v.x + v.y * v.y)

let total (vectors: Vector<'u> list) : Vector<'u> =
    List.fold (fun acc v -> acc + v) { x = 0.0<'u>; y = 0.0<'u> } vectors
