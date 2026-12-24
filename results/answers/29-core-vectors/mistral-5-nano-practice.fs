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

let length (vector: Vector<'u>) : float<'u> =
    let sumOfSquares = vector.x * vector.x + vector.y * vector.y
    LanguagePrimitives.FloatWithMeasure(sqrt (float sumOfSquares))

let total (vectors: Vector<'u> list) : Vector<'u> =
    let zero: float<'u> = LanguagePrimitives.FloatWithMeasure 0.0
    List.fold (fun sum vector -> sum + vector) { x = zero; y = zero } vectors
