module Solution

open System.Globalization

/// A price on the board: two decimals, separated by a point, whatever the current culture is.
let private money (price: decimal) =
    price.ToString("F2", CultureInfo.InvariantCulture)

/// A repair that has been taken in at the counter. Holds only the device.
type AcceptedRepair = private { Device: string }

/// An accepted repair that has been given a price. Holds only the device and that price.
type QuotedRepair = private { Device: string; Price: decimal }

/// A quoted repair the customer has approved. Holds only the device and the agreed price.
type ApprovedRepair = private { Device: string; Price: decimal }

/// A quoted repair the customer has turned down. Holds the device, the quoted price and the reason.
type DeclinedRepair = private { Device: string; Price: decimal; Reason: string }

/// An approved repair whose work is done. Holds the device, the price and the note about the work.
type FinishedRepair = private { Device: string; Price: decimal; Note: string }

/// The board in the workshop: a repair in any one of its five states.
type Repair =
    | Accepted of AcceptedRepair
    | Quoted of QuotedRepair
    | Approved of ApprovedRepair
    | Declined of DeclinedRepair
    | Finished of FinishedRepair

    /// Takes a device in and returns it as an accepted repair.
    static member accept (device: string) : AcceptedRepair =
        { Device = device }

    /// Puts a price on an accepted repair.
    static member quote (price: decimal) (repair: AcceptedRepair) : QuotedRepair =
        { Device = repair.Device; Price = price }

    /// Approves a quoted repair at its quoted price.
    static member approve (repair: QuotedRepair) : ApprovedRepair =
        { Device = repair.Device; Price = repair.Price }

    /// Turns a quoted repair down, recording why.
    static member decline (reason: string) (repair: QuotedRepair) : DeclinedRepair =
        { Device = repair.Device; Price = repair.Price; Reason = reason }

    /// Records the note about work that is done on an approved repair.
    static member finish (note: string) (repair: ApprovedRepair) : FinishedRepair =
        { Device = repair.Device; Price = repair.Price; Note = note }

    /// The price that was quoted and agreed for a finished repair.
    static member invoice (repair: FinishedRepair) : decimal =
        repair.Price

    /// One line for the board, with the values stored in the state filled in.
    static member describe (repair: Repair) : string =
        match repair with
        | Accepted r -> sprintf "%s: accepted" r.Device
        | Quoted r -> sprintf "%s: quoted %s" r.Device (money r.Price)
        | Approved r -> sprintf "%s: approved %s" r.Device (money r.Price)
        | Declined r -> sprintf "%s: declined %s, %s" r.Device (money r.Price) r.Reason
        | Finished r -> sprintf "%s: finished %s, %s" r.Device (money r.Price) r.Note
