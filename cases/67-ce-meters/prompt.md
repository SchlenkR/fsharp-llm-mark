Build a computation expression flow for values that arrive one after another, such as the readings of a meter. A flow takes one input per step, returns one output per step and can remember something from one step to the next.

- input is the flow that returns the input of the current step.
- previous start value is a flow that returns the value this line received in the step before, and start in the first step. start and value have the same type.
- scan folder start value is a flow that folds over all values this line has received so far, the current one included, and returns the new state. folder has the type 'state -> 'value -> 'state.
- let! runs another flow for the current step and binds its output. return ends the block with the output of the step. A finished block is a flow as well and can be used with let! in other blocks.
- run flow inputs runs a flow over a list of inputs, one step per input, and returns the list of outputs.

previous, scan and run take curried arguments. With usage from Contract.fs, run usage [1200; 1500; 1600] returns [0; 300; 100].

Rules:

- Every let! line has a memory of its own, also when two lines use the same flow, and at every level of nesting.
- A step runs each let! line of a block exactly once, from top to bottom. You do not need to support let! inside if, match or loops.
- Every call of run starts with empty memories. Calls can overlap, on different threads or one inside a step of another, without affecting or blocking each other.
- Inputs, outputs and memories can have any type. The memories in one block can have different types.
- Wrong types are compile errors, not exceptions at run time: inputs that do not fit the flow, let! lines in one block that expect different inputs, and a start that does not fit the value of previous or the folder of scan.

How a flow is represented is up to you.
