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

    let private formatPrice (price: decimal) : string =
        price.ToString("0.00", CultureInfo.InvariantCulture)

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

    let describe (repair: Repair) : string =
        match repair with
        | Accepted r -> sprintf "%s: accepted" r.Device
        | Quoted r -> sprintf "%s: quoted %s" r.Device (formatPrice r.Price)
        | Approved r -> sprintf "%s: approved %s" r.Device (formatPrice r.Price)
        | Declined r -> sprintf "%s: declined %s, %s" r.Device (formatPrice r.Price) r.Reason
        | Finished r -> sprintf "%s: finished %s, %s" r.Device (formatPrice r.Price) r.Note
