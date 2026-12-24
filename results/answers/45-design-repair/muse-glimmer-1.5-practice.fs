module Solution

open System.Globalization

type AcceptedRepair = private { Device: string }

type QuotedRepair = private { Device: string; Price: decimal }

type ApprovedRepair = private { Device: string; Price: decimal }

type DeclinedRepair = private { Device: string; Price: decimal; Reason: string }

type FinishedRepair = private { Device: string; Price: decimal; Note: string }

type Repair =
    | Accepted of AcceptedRepair
    | Quoted of QuotedRepair
    | Approved of ApprovedRepair
    | Declined of DeclinedRepair
    | Finished of FinishedRepair

module Repair =
    let accept (device: string) : AcceptedRepair =
        { Device = device }

    let quote (price: decimal) (repair: AcceptedRepair) : QuotedRepair =
        { Device = repair.Device; Price = price }

    let approve (repair: QuotedRepair) : ApprovedRepair =
        { Device = repair.Device; Price = repair.Price }

    let decline (reason: string) (repair: QuotedRepair) : DeclinedRepair =
        { Device = repair.Device; Price = repair.Price; Reason = reason }

    let finish (note: string) (repair: ApprovedRepair) : FinishedRepair =
        { Device = repair.Device; Price = repair.Price; Note = note }

    let invoice (repair: FinishedRepair) : decimal = repair.Price

    let private fmt (price: decimal) =
        price.ToString("F2", CultureInfo.InvariantCulture)

    let describe (repair: Repair) : string =
        match repair with
        | Accepted r -> $"{r.Device}: accepted"
        | Quoted r -> $"{r.Device}: quoted {fmt r.Price}"
        | Approved r -> $"{r.Device}: approved {fmt r.Price}"
        | Declined r -> $"{r.Device}: declined {fmt r.Price}, {r.Reason}"
        | Finished r -> $"{r.Device}: finished {fmt r.Price}, {r.Note}"
