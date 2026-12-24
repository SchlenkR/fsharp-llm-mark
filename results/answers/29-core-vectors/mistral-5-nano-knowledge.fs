module Solution

type Vector<[<Measure>] 'u> =
    { x: float<'u>
      y: float<'u> }
    static member (+) (left: Vector<'u>, right: Vector<'u>) : Vector<'u> =
        { x = left.x + right.x
          y = left.y + right.y }

    static member inline (*) (vector: Vector<'u>, factor: float<'v>) : Vector<'u * 'v> =
        { x = vector.x * factor
          y = vector.y * factor }

let inline length (vector: Vector<'u>) : float<'u> =
    let squaredLength = vector.x * vector.x + vector.y * vector.y
    sqrt (float squaredLength) |> LanguagePrimitives.FloatWithMeasure

let total (vectors: Vector<'u> list) : Vector<'u> =
    let zero: Vector<'u> = { x = 0.0<'u>; y = 0.0<'u> }
    List.fold (fun sum vector -> sum + vector) zero vectors
