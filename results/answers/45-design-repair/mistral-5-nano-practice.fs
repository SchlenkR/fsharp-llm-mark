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

    let quote (price: decimal) (accepted: AcceptedRepair) : QuotedRepair =
        { Device = accepted.Device
          Price = price }

    let approve (quoted: QuotedRepair) : ApprovedRepair =
        { Device = quoted.Device
          Price = quoted.Price }

    let decline (reason: string) (quoted: QuotedRepair) : DeclinedRepair =
        { Device = quoted.Device
          Price = quoted.Price
          Reason = reason }

    let finish (note: string) (approved: ApprovedRepair) : FinishedRepair =
        { Device = approved.Device
          Price = approved.Price
          Note = note }

    let invoice (finished: FinishedRepair) : decimal =
        finished.Price

    let private formatPrice (price: decimal) : string =
        price.ToString("F2", CultureInfo.InvariantCulture)

    let describe (repair: Repair) : string =
        match repair with
        | Accepted accepted ->
            $"{accepted.Device}: accepted"
        | Quoted quoted ->
            $"{quoted.Device}: quoted {formatPrice quoted.Price}"
        | Approved approved ->
            $"{approved.Device}: approved {formatPrice approved.Price}"
        | Declined declined ->
            $"{declined.Device}: declined {formatPrice declined.Price}, {declined.Reason}"
        | Finished finished ->
            $"{finished.Device}: finished {formatPrice finished.Price}, {finished.Note}"
