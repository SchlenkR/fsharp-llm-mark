equal [3, 3; -2, 3; 4, 5] Contract.sample
equal [3, 3] (run Contract.rise [3])
equal [3, 3; -2, 3; 4, 5] (run Contract.rise [3; 1; 5])
equal [] (run Contract.rise [])

let nested =
    flow {
        let! change, highest = Contract.rise
        let! sum = scan (+) 0 (change + highest)
        let! text = previous "none" (string sum)
        return text
    }

equal ["none"; "6"; "7"] (run nested [3; 1; 5])

// The LLM does not see the checks from here on.

let twice =
    flow {
        let! word = input
        let! first = previous "-" word
        let! second = previous "-" first
        let! length = scan (fun total (it: string) -> total + it.Length) 0 word
        return $"{second}{first}{word}{length}"
    }

equal ["--a1"; "-abb3"; "abbc4"] (run twice ["a"; "bb"; "c"])

let counters =
    flow {
        let! left = Contract.rise
        let! right = Contract.rise
        return left = right
    }

equal [true; true; true] (run counters [4; 2; 9])

let inside = run (flow { let! value = input
                         let! sum = scan (+) 0 value
                         return sum, run Contract.rise [value] }) [1; 2]
equal [1, [1, 1]; 3, [2, 2]] inside

let anyInputs random = several random 10 (fun it -> it.Next(-9, 10))

samples 100 anyInputs (fun inputs ->
    let expected = List.zip (List.pairwise (0 :: inputs) |> List.map (fun (a, b) -> b - a)) (List.scan max 0 inputs |> List.tail)
    equal expected (run Contract.rise inputs))
