let culture = Globalization.CultureInfo "de-DE"
Globalization.CultureInfo.CurrentCulture <- culture

equal
    ["bike: accepted"
     "trailer: quoted 45.00"
     "racer: approved 0.90"
     "scooter: declined 80.00, too expensive"
     "tandem: finished 120.50, new brakes"]
    (Contract.lines Contract.board)

equal 120.5m (Contract.income Contract.board)
equal "trailer: approved 45.00" (Contract.board |> Contract.approveAll |> Contract.lines |> List.item 1)

// The LLM does not see the checks from here on.

let accepted = Repair.accept "a"
let cheap, dear = Repair.quote 1m accepted, Repair.quote 2m accepted
equal ["a: accepted"; "a: quoted 1.00"; "a: quoted 2.00"] (Contract.lines [Accepted accepted; Quoted cheap; Quoted dear])

let approved = Repair.approve cheap

let states = [
    "quoted", typeOf cheap, ["quote"]
    "approved", typeOf approved, ["approve"]
    "declined", typeOf Contract.declined, ["decline"]
    "finished", typeOf Contract.finished, ["finish"]
]

for state, target, allowed in states do
    let found = leaks target |> List.filter (fun it -> not (List.contains (it.Split('.') |> Array.last) allowed))
    equal (state, [], []) (state, openings target, found)

// The invoice has the price as it was quoted, not as it is shown.
equal 1.005m (Repair.accept "a" |> Repair.quote 1.005m |> Repair.approve |> Repair.finish "done" |> Repair.invoice)
