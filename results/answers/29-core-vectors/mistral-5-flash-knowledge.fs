module Solution

type Vector<'u> =
    { x: float<'u>
      y: float<'u> }
    static member (+) (left: Vector<'u>, right: Vector<'u>) : Vector<'u> =
        { x = left.x + right.x
          y = left.y + right.y }
    static member (*) (vector: Vector<'u>, factor: float<'v>) =
        { x = vector.x * factor
          y = vector.y * factor }

let inline length (vector: Vector<'u>) : float<'u> =
    sqrt (vector.x * vector.x + vector.y * vector.y)

let total (vectors: Vector<'u> list) : Vector<'u> =
    List.fold (+) { x = 0.0<'u>; y = 0.0<'u> } vectors
