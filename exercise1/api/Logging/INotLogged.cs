namespace StargateAPI.Logging
{
    /// <summary>
    /// Marks a MediatR request that RequestLoggingBehavior doesn't log when it succeeds. Failures are
    /// still logged by GlobalExceptionHandler.
    /// </summary>
    public interface INotLogged
    {
    }
}
