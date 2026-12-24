module Solution

type Vector<'u> =
    { x: float<'u>; y: float<'u> }
    static member (+) (a: Vector<'u>, b: Vector<'u>) : Vector<'u> =
        { x = a.x + b.x; y = a.y + b.y }
    static member (*) (v: Vector<'u>, factor: float<'v>) : Vector<'u*'v> =
        { x = v.x * factor; y = v.y * factor }

let length (v: Vector<'u>) : float<'u> =
    let sq = v.x * v.x + v.y * v.y
    sqrt (float sq) * 1.0<'u>

let total (vectors: Vector<'u> list) : Vector<'u> =
    vectors |> List.fold (fun acc v -> acc + v) { x = 0.0<'u>; y = 0.0<'u> }
