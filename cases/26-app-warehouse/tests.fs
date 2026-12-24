// Reservations stay in the warehouse but are no longer free
equal ["OK"; "OK"; "10 7"; "OK"; "10 10"] Contract.sample
equal [] (run [])
equal ["0 0"; "NOTHING"] (run ["STOCK bolt"; "UNDO"])
// Only free pieces can be reserved
equal ["OK"; "OK"; "SHORT 2"; "OK"; "SHORT 0"; "5 0"]
    (run ["RECEIVE bolt 5"; "RESERVE a bolt 3"; "RESERVE b bolt 3"; "RESERVE b bolt 2"; "RESERVE c bolt 1"; "STOCK bolt"])
equal ["SHORT 0"; "UNKNOWN"] (run ["RESERVE a nut 1"; "SHIP a"])
// Shipping and cancelling concern every item of one order
equal ["OK"; "OK"; "OK"; "OK"; "OK"; "OK"; "OK"; "6 5"; "4 4"; "UNKNOWN"]
    (run ["RECEIVE bolt 9"; "RECEIVE nut 6"; "RESERVE a bolt 2"; "RESERVE a nut 2"; "RESERVE b bolt 1"; "RESERVE a bolt 1"; "SHIP a"; "STOCK bolt"; "STOCK nut"; "SHIP a"])
equal ["OK"; "OK"; "OK"; "OK"; "4 3"; "UNKNOWN"; "OK"; "3 3"]
    (run ["RECEIVE bolt 4"; "RESERVE a bolt 2"; "RESERVE b bolt 1"; "CANCEL a"; "STOCK bolt"; "CANCEL a"; "SHIP b"; "STOCK bolt"])

// The LLM does not see the checks from here on.

// Taking back a shipment restores stock and reservations
equal ["OK"; "OK"; "OK"; "OK"; "1 1"; "OK"; "4 1"; "OK"; "1 1"]
    (run ["RECEIVE bolt 4"; "RESERVE a bolt 2"; "RESERVE a bolt 1"; "SHIP a"; "STOCK bolt"; "UNDO"; "STOCK bolt"; "SHIP a"; "STOCK bolt"])
equal ["OK"; "OK"; "OK"; "5 5"; "OK"; "5 2"; "UNKNOWN"; "OK"; "5 5"]
    (run ["RECEIVE bolt 5"; "RESERVE a bolt 3"; "CANCEL a"; "STOCK bolt"; "UNDO"; "STOCK bolt"; "CANCEL b"; "CANCEL a"; "STOCK bolt"])
// Taking back goes further and further, only over changes
equal ["OK"; "OK"; "SHORT 1"; "3 1"; "INVALID"; "OK"; "3 3"; "OK"; "0 0"; "NOTHING"; "OK"; "7 7"]
    (run ["RECEIVE bolt 3"; "RESERVE a bolt 2"; "RESERVE b bolt 2"; "STOCK bolt"; "undo"; "UNDO"; "STOCK bolt"; "UNDO"; "STOCK bolt"; "UNDO"; "RECEIVE bolt 7"; "STOCK bolt"])
// Lines that are not commands
equal ["INVALID"; "INVALID"; "INVALID"; "INVALID"; "INVALID"; "INVALID"; "INVALID"; "INVALID"; "INVALID"; "0 0"]
    (run [""; "RECEIVE bolt"; "RECEIVE bolt 0"; "RECEIVE bolt -1"; "RECEIVE bolt +1"; "RECEIVE  bolt 1"; "RECEIVE bolt 1 "; "receive bolt 1"; "UNDO 1"; "STOCK bolt"])
