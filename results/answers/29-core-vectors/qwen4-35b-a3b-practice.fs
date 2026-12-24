module Solution

type Vector<[<Measure>] 'u> =
    { x: float<'u>
      y: float<'u> }

    static member inline (+) (a: Vector<'u>, b: Vector<'u>) : Vector<'u> =
        { x = a.x + b.x; y = a.y + b.y }

    static member inline (*) (v: Vector<'u>, k: float<'w>) : Vector<'u * 'w> =
        { x = v.x * k; y = v.y * k }

let inline length (v: Vector<'u>) : float<'u> =
    sqrt (v.x * v.x + v.y * v.y)

let inline total (vs: Vector<'u> list) : Vector<'u> =
    List.foldBack (+) vs { x = 0.0<_>; y = 0.0<_> }
