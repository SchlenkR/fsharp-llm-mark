module Solution

open System.Globalization

type AcceptedRepair = { Device: string }

type QuotedRepair = { Device: string; Price: decimal }

type ApprovedRepair = { Device: string; Price: decimal }

type DeclinedRepair = { Device: string; Price: decimal; Reason: string }

type FinishedRepair = { Device: string; Price: decimal; Note: string }

[<AutoOpen>]
module Repair =

    type Repair =
        | Accepted of AcceptedRepair
        | Quoted of QuotedRepair
        | Approved of ApprovedRepair
        | Declined of DeclinedRepair
        | Finished of FinishedRepair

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

    let invoice (repair: FinishedRepair) : decimal =
        repair.Price

    let private money (price: decimal) =
        price.ToString("F2", CultureInfo.InvariantCulture)

    let describe (repair: Repair) : string =
        match repair with
        | Accepted r -> $"{r.Device}: accepted"
        | Quoted r -> $"{r.Device}: quoted {money r.Price}"
        | Approved r -> $"{r.Device}: approved {money r.Price}"
        | Declined r -> $"{r.Device}: declined {money r.Price}, {r.Reason}"
        | Finished r -> $"{r.Device}: finished {money r.Price}, {r.Note}"
