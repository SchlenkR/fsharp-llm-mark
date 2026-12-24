module Contract

open Given
open Solution

let settings (entries: (string * Node) list) : Map<string, Node> = Map entries

let original = settings ["title", Value "Shop"; "mail", Group (settings ["host", Value "a"; "port", Value "25"])]
let mine = settings ["title", Value "Store"; "mail", Group (settings ["host", Value "a"; "port", Value "587"])]
let theirs = settings ["title", Value "Shop"; "mail", Group (settings ["host", Value "b"; "port", Value "25"])]

let merged: Result<Map<string, Node>, Conflict list> = merge original mine theirs
