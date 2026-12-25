Write a small navigation library that tells when two ships will be closest to each other. It uses F# units of measure, so that mixing up miles, kilometres, hours or speeds does not compile. The caller defines the units, as Contract.fs does. Everything must work for any unit of length and any unit of time.

Vector is a record with the fields X and Y, both floats with the same unit. Any unit is possible.
- a + b adds two vectors of the same unit.
- vector * factor scales a vector. The factor is a float with any unit or none. The result has the product of both units, so a velocity times a duration is a distance.
- List.sum works on a list of vectors. The sum of an empty list is the zero vector.

Ship is a record with the fields Position and Velocity, both vectors. The unit of the velocity follows from the units of length and time.

closestApproach takes two ships that keep their velocity and returns a record Approach with two fields. After is the time from now until the ships are closest to each other. Distance is their distance at that moment. The past does not count: if the ships never get closer than they are now, After is zero and Distance is their current distance. This is also the case for ships with the same velocity.

Example: a ferry heads east at 8 knots. A buoy lies 4 nautical miles east and 3 nautical miles north of it. They are closest after 0.5 hours, at a distance of 3 nautical miles.

These must be compile errors:
- adding vectors of different units, such as a position and a velocity
- using a position as the velocity of a ship
- passing two ships with different units of length or time to closestApproach
- using any result in the wrong unit

The tests allow for small rounding errors.
