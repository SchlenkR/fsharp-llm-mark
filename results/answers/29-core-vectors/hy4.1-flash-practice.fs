module Solution

type Vector<[<Measure>] 'u> =
    { x: float<'u>
      y: float<'u> }

    static member (+) (left: Vector<'u>, right: Vector<'u>) =
        { x = left.x + right.x
          y = left.y + right.y }

    static member inline (*) (vector: Vector<'u>, factor: float<'v>) : Vector<'u * 'v> =
        { x = vector.x * factor
          y = vector.y * factor }

let length (vector: Vector<'u>) : float<'u> =
    sqrt (vector.x * vector.x + vector.y * vector.y)

let total (vectors: Vector<'u> list) : Vector<'u> =
    List.fold (fun acc v -> acc + v) { x = 0.0<_>; y = 0.0<_> } vectors
