Model a repair in a bicycle workshop. Device names, reasons and notes are plain strings here, prices are plain decimals and are not checked.

- Repair.accept takes the device and returns an accepted repair.
- Repair.quote takes a price and an accepted repair and returns a quoted repair.
- Repair.approve takes a quoted repair and returns an approved repair.
- Repair.decline takes a reason and a quoted repair and returns a declined repair.
- Repair.finish takes a note about the work and an approved repair and returns a finished repair.
- Repair.invoice takes a finished repair and returns the quoted price.

All arguments are curried, the repair comes last. The compiler has to enforce the order: any other step, such as finishing a repair without approval, approving a declined one or asking for the invoice of an unfinished one, must not compile. The functions therefore cannot fail. They return the plain repair without option or Result and never throw. Other files have no way to build a repair in one of the last four states except through these functions.

The board in the workshop shows repairs of all states together. Define a union Repair for it with the cases Accepted, Quoted, Approved, Declined and Finished, each holding a repair in that state. Repair.describe takes a Repair and returns one of these lines with the stored values filled in. Prices have two decimals and a point:

- "bike: accepted"
- "bike: quoted 45.00"
- "bike: approved 45.00"
- "bike: declined 45.00, too expensive"
- "bike: finished 45.00, new chain"

The names and the structure of the types behind the five states are up to you. A state holds only data that exists in it, and stores nothing twice.
