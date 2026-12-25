module Contract

open Solution

type Report = {
    Used: int
    Peak: int
    HighHours: int
}

// The meter is read once per hour and shows the total consumption in watt hours.
let usage =
    flow {
        let! reading = input
        let! before = previous None (Some reading)

        return
            match before with
            | Some before -> reading - before
            | None -> 0
    }

// Counts how many hours in a row the usage has been above the limit.
let hoursAbove limit =
    flow {
        let! used = usage
        let! hours = scan (fun hours isAbove -> if isAbove then hours + 1 else 0) 0 (used > limit)
        return hours
    }

let report =
    flow {
        let! used = usage
        let! peak = scan max 0 used
        let! highHours = hoursAbove 250

        return {
            Used = used
            Peak = peak
            HighHours = highHours
        }
    }

let summarize (readings: int list) : Report list = run report readings
