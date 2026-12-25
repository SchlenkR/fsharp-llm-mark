module Solution

open System.Globalization

type AcceptedRepair = { Device: string }

type QuotedRepair = { Device: string; Price: decimal }

type ApprovedRepair = { Device: string; Price: decimal }

type DeclinedRepair = { Device: string; Price: decimal; Reason: string }

type FinishedRepair = { Device: string; Price: decimal; Note: string }

type Repair =
    | Accepted of AcceptedRepair
    | Quoted of QuotedRepair
    | Approved of ApprovedRepair
    | Declined of DeclinedRepair
    | Finished of FinishedRepair

    static member accept (device: string) : AcceptedRepair =
        { Device = device }

    static member quote (price: decimal) (accepted: AcceptedRepair) : QuotedRepair =
        { Device = accepted.Device
          Price = price }

    static member approve (quoted: QuotedRepair) : ApprovedRepair =
        { Device = quoted.Device
          Price = quoted.Price }

    static member decline (reason: string) (quoted: QuotedRepair) : DeclinedRepair =
        { Device = quoted.Device
          Price = quoted.Price
          Reason = reason }

    static member finish (note: string) (approved: ApprovedRepair) : FinishedRepair =
        { Device = approved.Device
          Price = approved.Price
          Note = note }

    static member invoice (finished: FinishedRepair) : decimal =
        finished.Price

    static member describe (repair: Repair) : string =
        let priceText (price: decimal) =
            price.ToString("0.00", CultureInfo.InvariantCulture)

        match repair with
        | Accepted it -> $"{it.Device}: accepted"
        | Quoted it -> $"{it.Device}: quoted {priceText it.Price}"
        | Approved it -> $"{it.Device}: approved {priceText it.Price}"
        | Declined it -> $"{it.Device}: declined {priceText it.Price}, {it.Reason}"
        | Finished it -> $"{it.Device}: finished {priceText it.Price}, {it.Note}"
