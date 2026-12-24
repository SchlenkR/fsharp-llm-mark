module Solution

open System
open System.Globalization

type Start = private | Start
type Price = private Price of decimal
type Approval = private Approval of decimal
type Refusal = private Refusal of decimal * reason: string
type Work = private Work of decimal * note: string

[<NoComparison>]
type Job<'stage> = private { Device: string; Stage: 'stage }

type Repair =
    | Accepted of Job<Start>
    | Quoted of Job<Price>
    | Approved of Job<Approval>
    | Declined of Job<Refusal>
    | Finished of Job<Work>

module Repair =
    let private go stage job = { Device = job.Device; Stage = stage }
    let accept device = { Device = device; Stage = Start }
    let quote price (job: Job<Start>) = go (Price price) job
    let approve ({ Stage = Price price } as job) = go (Approval price) job
    let decline reason ({ Stage = Price price } as job) = go (Refusal (price, reason)) job
    let finish note ({ Stage = Approval price } as job) = go (Work (price, note)) job
    let invoice { Stage = Work (price, _) } = price

    let private money (price: decimal) = price.ToString("F2", CultureInfo.InvariantCulture)

    let describe = function
        | Accepted it -> String.Concat(it.Device, ": accepted")
        | Quoted { Device = device; Stage = Price price } -> $"{device}: quoted {money price}"
        | Approved { Device = device; Stage = Approval price } -> $"{device}: approved {money price}"
        | Declined { Device = device; Stage = Refusal (price, reason) } -> $"{device}: declined {money price}, {reason}"
        | Finished { Device = device; Stage = Work (price, note) } -> $"{device}: finished {money price}, {note}"
