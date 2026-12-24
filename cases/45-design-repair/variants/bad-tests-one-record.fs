module Solution

open System.Globalization

type RepairData = private { Device: string; Price: decimal option; Text: string option }

type Repair =
    | Accepted of RepairData
    | Quoted of RepairData
    | Approved of RepairData
    | Declined of RepairData
    | Finished of RepairData

module Repair =
    let accept device = { Device = device; Price = None; Text = None }
    let quote price repair = { repair with Price = Some price }
    let approve (repair: RepairData) = repair
    let decline reason repair = { repair with Text = Some reason }
    let finish note repair = { repair with Text = Some note }
    let invoice repair = Option.get repair.Price

    let describe repair =
        let line state it =
            let price = (Option.get it.Price).ToString("0.00", CultureInfo.InvariantCulture)
            $"{it.Device}: {state} {price}"

        match repair with
        | Accepted it -> $"{it.Device}: accepted"
        | Quoted it -> line "quoted" it
        | Approved it -> line "approved" it
        | Declined it -> $"""{line "declined" it}, {it.Text.Value}"""
        | Finished it -> $"""{line "finished" it}, {it.Text.Value}"""
