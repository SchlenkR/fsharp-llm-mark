Build a computation expression flow for signals. A flow turns input values into output values, one per step, and can remember something between steps.

- input is the flow that returns the current input value.
- previous start value returns the value that this line received in the step before, and start in the first step.
- scan folder start value folds over all values this line has received so far, the current one included, and returns the new state.
- let! runs another flow for the current step and binds its output. return ends the block with the output of the step. A finished block is a flow and can be used with let! in other blocks.
- run takes a flow and a list of inputs as curried arguments and returns the list of outputs.

Every let! line has a memory of its own, also when the same flow is used twice. Memories can have different types. Each call of run starts from the beginning, and building a flow or calling run twice at the same time changes nothing for the others. Input, memory and output can have any type. previous and scan take their arguments curried. How a flow is represented is up to you.
