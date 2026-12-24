module Solution

type internal AcceptedState = { Device: string }
type internal QuotedState = { Device: string; Price: decimal }
type internal ApprovedState = { Device: string; Price: decimal }
type internal DeclinedState = { Device: string; Price: decimal; Reason: string }
type internal FinishedState = { Device: string; Price: decimal; Note: string }

type Repair =
    | Accepted of AcceptedState
    | Quoted of QuotedState
    | Approved of ApprovedState
    | Declined of DeclinedState
    | Finished of FinishedState

module Repair =
    let accept device =
        Accepted { Device = device }

    let quote price repair =
        match repair with
        | Accepted s -> Quoted { Device = s.Device; Price = price }
        | _ -> invalidOp "impossible"

    let approve repair =
        match repair with
        | Quoted s -> Approved { Device = s.Device; Price = s.Price }
        | _ -> invalidOp "impossible"

    let decline reason repair =
        match repair with
        | Quoted s -> Declined { Device = s.Device; Price = s.Price; Reason = reason }
        | _ -> invalidOp "impossible"

    let finish note repair =
        match repair with
        | Approved s -> Finished { Device = s.Device; Price = s.Price; Note = note }
        | _ -> invalidOp "impossible"

    let invoice repair =
        match repair with
        | Finished s -> s.Price
        | _ -> invalidOp "impossible"

    let describe repair =
        let price (p: decimal) = p.ToString("0.00")
        match repair with
        | Accepted s -> sprintf "%s: accepted" s.Device
        | Quoted s -> sprintf "%s: quoted %s" s.Device (price s.Price)
        | Approved s -> sprintf "%s: approved %s" s.Device (price s.Price)
        | Declined s -> sprintf "%s: declined %s, %s" s.Device (price s.Price) s.Reason
        | Finished s -> sprintf "%s: finished %s, %s" s.Device (price s.Price) s.Note
