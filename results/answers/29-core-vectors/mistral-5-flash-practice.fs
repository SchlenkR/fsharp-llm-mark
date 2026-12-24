module Solution

open Microsoft.FSharp.Core

type Vector<[<Measure>] 'u> =
    { x: float<'u>
      y: float<'u> }

    static member (+) (a: Vector<'u>, b: Vector<'u>) =
        { x = a.x + b.x
          y = a.y + b.y }

    static member (*) (v: Vector<'u>, factor: float<'v>) =
        { x = v.x * factor
          y = v.y * factor }

let length (v: Vector<'u>) : float<'u> =
    LanguagePrimitives.FloatWithMeasure
        (sqrt (float (v.x * v.x + v.y * v.y)))

let total (vectors: Vector<'u> list) : Vector<'u> =
    let zero = LanguagePrimitives.FloatWithMeasure<'u> 0.0
    List.fold (fun acc v -> acc + v) { x = zero; y = zero } vectors
