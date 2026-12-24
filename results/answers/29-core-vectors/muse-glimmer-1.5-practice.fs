module Solution

open Microsoft.FSharp.Core

type Vector<[<Measure>] 'u> =
    { x: float<'u>
      y: float<'u> }

    static member (+) (a: Vector<'u>, b: Vector<'u>) : Vector<'u> =
        { x = a.x + b.x; y = a.y + b.y }

    static member (*) (a: Vector<'u>, factor: float<'v>) : Vector<'u * 'v> =
        { x = a.x * factor; y = a.y * factor }

let length (v: Vector<'u>) : float<'u> =
    sqrt (v.x * v.x + v.y * v.y)

let total (vectors: Vector<'u> list) : Vector<'u> =
    List.fold
        (fun acc v -> acc + v)
        { x = LanguagePrimitives.FloatWithMeasure 0.0
          y = LanguagePrimitives.FloatWithMeasure 0.0 }
        vectors
