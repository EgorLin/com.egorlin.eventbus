namespace EgorLin.EventBus
{
    public delegate void EventCallback<T>(in T value);

    public delegate void EventCallback<in TState, T>(TState state, in T value) where TState : class;
}
