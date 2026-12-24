module Solution

type Vector<[<Measure>] 'u> = {
    x: float<'u>
    y: float<'u>
} with
    static member (+) (a: Vector<'u>, b: Vector<'v>) : Vector<'u> =
        { x = a.x + LanguagePrimitives.FloatWithMeasure<'u> (float b.x)
          y = a.y + LanguagePrimitives.FloatWithMeasure<'u> (float b.y) }

    static member (*) (vector: Vector<'u>, factor: float<'v>) : Vector<'u 'v> =
        { x = vector.x * factor; y = vector.y * factor }

let length (vector: Vector<'u>) : float<'u> =
    sqrt (vector.x * vector.x + vector.y * vector.y)

let total (vectors: Vector<'u> list) : Vector<'u> =
    List.fold (+) { x = 0.0<_>; y = 0.0<_> } vectors
