module Solution

type Vector<[<Measure>] 'u> =
    { x: float<'u>
      y: float<'u> }

    static member (+) (a: Vector<'u>, b: Vector<'u>) : Vector<'u> =
        { x = a.x + b.x
          y = a.y + b.y }

    static member (*) (v: Vector<'u>, factor: float<'v>) : Vector<'u * 'v> =
        { x = v.x * factor
          y = v.y * factor }

let length (v: Vector<'u>) : float<'u> =
    let squared = float (v.x * v.x + v.y * v.y)
    LanguagePrimitives.FloatWithMeasure (sqrt squared)

let total (vectors: Vector<'u> list) : Vector<'u> =
    let zero : Vector<'u> =
        { x = LanguagePrimitives.FloatWithMeasure 0.0
          y = LanguagePrimitives.FloatWithMeasure 0.0 }
    List.fold (+) zero vectors
