namespace EurocatFlightPlanWindow.Messages;

/// <summary>
/// The controller connected to the network, or disconnected from it (<c>Network.ValidATC</c> changed). The recipients
/// can receive this message on any thread.
/// </summary>
public record NetworkConnectionChangedMessage;
