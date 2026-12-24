module Solution

type Vector<[<Measure>] 'u> = {
    x: float<'u>
    y: float<'u>
} with
    static member (+) (a: Vector<'u>, b: Vector<'u>) : Vector<'u> =
        { x = a.x + b.x; y = a.y + b.y }

    static member (*) (vector: Vector<'u>, factor: float<'v>) : Vector<'u 'v> =
        { x = vector.x * factor; y = vector.y * factor }

let length (vector: Vector<'u>) : float<'u> =
    sqrt (vector.x * vector.x + vector.y * vector.y)

let total (vectors: Vector<'u> list) : Vector<'u> =
    List.fold (+) { x = 0.0<_>; y = 0.0<_> } vectors
