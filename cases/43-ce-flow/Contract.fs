module Contract

open Solution

let rise =
    flow {
        let! value = input
        let! before = previous 0 value
        let! highest = scan max 0 value
        return value - before, highest
    }

let sample: (int * int) list = run rise [3; 1; 5]
