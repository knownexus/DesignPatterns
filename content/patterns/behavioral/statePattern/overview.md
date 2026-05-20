The State pattern allows an object to change its behaviour when its state changes. The object will appear to change its class. Instead of large switch statements on state, each state is a class with its own behaviour.

In DDD, this pattern maps directly to aggregate state machines — an Order in Draft state behaves differently from an Order in Submitted state.