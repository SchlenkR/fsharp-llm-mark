[<Measure>] type kg

equal 10.0 (float Contract.distance)
equal (6.0, 8.0) (float Contract.path.x, float Contract.path.y)
equal (7.0, 7.0) (float Contract.target.x, float Contract.target.y)
equal (13.0, 15.0) (float Contract.sum.x, float Contract.sum.y)
equal (0.0, 0.0) (float Contract.nothing.x, float Contract.nothing.y)

// The LLM does not see the checks from here on.

let weight: Vector<kg> = { x = -5.0<kg>; y = 12.0<kg> }
let size: float<kg> = length weight
let squared: Vector<kg^2> = weight * 2.0<kg>
let plain: Vector<kg> = weight * 0.5
equal 13.0 (float size)
equal (-10.0, 24.0) (float squared.x, float squared.y)
equal (-2.5, 6.0) (float plain.x, float plain.y)
