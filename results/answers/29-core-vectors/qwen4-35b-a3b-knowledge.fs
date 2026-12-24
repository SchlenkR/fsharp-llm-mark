module Solution

type Vector<'u> =
    {
        x: float<'u>
        y: float<'u>
    }

    static member inline (+) (a: Vector<'u>, b: Vector<'u>) : Vector<'u> =
        { x = a.x + b.x; y = a.y + b.y }

    static member inline (*) (a: Vector<'u>, b: float<'v>) : Vector<'u * 'v> =
        { x = a.x * b; y = a.y * b }

let inline length (v: Vector<'u>) : float<'u> =
    sqrt (v.x * v.x + v.y * v.y)

let inline total (vs: list<Vector<'u>>) : Vector<'u> =
    List.fold (fun acc v -> acc + v) { x = 0.0<'u>; y = 0.0<'u> } vs
