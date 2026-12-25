module Solution

type private AcceptedRepair = { Device: string }

type private QuotedRepair = { Device: string; Price: decimal }

type private ApprovedRepair = { Device: string; Price: decimal }

type private DeclinedRepair = { Device: string; Price: decimal; Reason: string }

type private FinishedRepair = { Device: string; Price: decimal; Note: string }

type Repair =
    | Accepted of AcceptedRepair
    | Quoted of QuotedRepair
    | Approved of ApprovedRepair
    | Declined of DeclinedRepair
    | Finished of FinishedRepair

module Repair =
    let accept (device: string) : AcceptedRepair =
        { Device = device }

    let quote (price: decimal) (accepted: AcceptedRepair) : QuotedRepair =
        { Device = accepted.Device; Price = price }

    let approve (quoted: QuotedRepair) : ApprovedRepair =
        { Device = quoted.Device; Price = quoted.Price }

    let decline (reason: string) (quoted: QuotedRepair) : DeclinedRepair =
        { Device = quoted.Device; Price = quoted.Price; Reason = reason }

    let finish (note: string) (approved: ApprovedRepair) : FinishedRepair =
        { Device = approved.Device; Price = approved.Price; Note = note }

    let invoice (finished: FinishedRepair) : decimal =
        finished.Price

    let private formatPrice (price: decimal) : string =
        price.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)

    let describe (repair: Repair) : string =
        match repair with
        | Accepted it -> sprintf "%s: accepted" it.Device
        | Quoted it -> sprintf "%s: quoted %s" it.Device (formatPrice it.Price)
        | Approved it -> sprintf "%s: approved %s" it.Device (formatPrice it.Price)
        | Declined it -> sprintf "%s: declined %s, %s" it.Device (formatPrice it.Price) it.Reason
        | Finished it -> sprintf "%s: finished %s, %s" it.Device (formatPrice it.Price) it.Note
