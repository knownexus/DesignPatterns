// Stateless setup:
var machine = new StateMachine<State, Trigger>(State.Draft);
machine.Configure(State.Draft)
    .Permit(Trigger.Submit, State.Submitted);