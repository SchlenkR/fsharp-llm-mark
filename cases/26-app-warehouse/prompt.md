Build the core of a small warehouse. Implement run taking a list of command lines and returning one reply string per line. Every call starts with an empty warehouse. No I/O. Tokens are nonempty and separated by exactly one space.

- RECEIVE item count adds pieces to the stock and replies OK.
- RESERVE order item count sets free pieces aside for an order and replies OK. An order can reserve several items, and the same item more than once. If fewer pieces are free, reply SHORT followed by the number of free pieces, for example SHORT 3.
- SHIP order takes all pieces reserved for the order out of the warehouse and replies OK.
- CANCEL order gives up all reservations of the order and replies OK.
- STOCK item replies with the number of pieces in the warehouse and the number of free pieces, for example 10 7. Reserved pieces are in the warehouse but not free. An item that was never received has 0 0.
- UNDO takes back the latest RECEIVE, RESERVE, SHIP or CANCEL that replied OK and has not been taken back yet, and replies OK. Repeated UNDO goes further back. If nothing is left to take back, reply NOTHING.
- SHIP and CANCEL reply UNKNOWN for an order without reservations.
- All other lines reply INVALID. Only commands that reply OK change the warehouse.

A count is a positive whole number written with digits only. All counts and totals fit into a 32-bit signed integer. Design the internal types and functions yourself.
