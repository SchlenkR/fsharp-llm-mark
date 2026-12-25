module Solution

open System.Globalization

type AcceptedRepair = private { Device: string }
type QuotedRepair = private { Repair: AcceptedRepair; Price: decimal }
type ApprovedRepair = private { Quote: QuotedRepair }
type DeclinedRepair = private { Quote: QuotedRepair; Reason: string }
type FinishedRepair = private { Quote: QuotedRepair; Note: string }

type Repair =
    | Accepted of AcceptedRepair
    | Quoted of QuotedRepair
    | Approved of ApprovedRepair
    | Declined of DeclinedRepair
    | Finished of FinishedRepair

module Repair =
    let accept device : AcceptedRepair = { Device = device }
    let quote price repair : QuotedRepair = { Repair = repair; Price = price }
    let approve quote : ApprovedRepair = { Quote = quote }
    let decline reason quote : DeclinedRepair = { Quote = quote; Reason = reason }
    let finish note (repair: ApprovedRepair) : FinishedRepair = { Quote = repair.Quote; Note = note }
    let invoice (repair: FinishedRepair) = System.Math.Round(repair.Quote.Price, 2)

    let describe repair =
        let line state (quote: QuotedRepair) =
            let price = quote.Price.ToString("0.00", CultureInfo.InvariantCulture)
            $"{quote.Repair.Device}: {state} {price}"

        match repair with
        | Accepted it -> $"{it.Device}: accepted"
        | Quoted it -> line "quoted" it
        | Approved it -> line "approved" it.Quote
        | Declined it -> $"""{line "declined" it.Quote}, {it.Reason}"""
        | Finished it -> $"""{line "finished" it.Quote}, {it.Note}"""
