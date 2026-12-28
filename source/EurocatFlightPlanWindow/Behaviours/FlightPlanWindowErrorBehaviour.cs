using CommunityToolkit.Mvvm.Messaging;
using EurocatFlightPlanWindow.Contracts;
using EurocatFlightPlanWindow.FlightPlans;
using EurocatFlightPlanWindow.Messages;
using MediatR;
using Microsoft.Extensions.Logging;
using vatsys;

namespace EurocatFlightPlanWindow.Behaviours;

/// <summary>
/// Shows the errors of the requests from a Flight Plan Window in the message area of the window, the same as the
/// vatSys window. Then the handlers only throw an exception when a function cannot be done.
/// </summary>
/// <remarks>
/// After an error, the request completes with the default response (for example, <c>false</c>). The behaviour does
/// nothing for the requests that are not <see cref="IFlightPlanWindowRequest"/>.
/// </remarks>
public class FlightPlanWindowErrorBehaviour<TRequest, TResponse>(
    IMessenger messenger,
    ILogger<FlightPlanWindowErrorBehaviour<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (request is not IFlightPlanWindowRequest windowRequest)
            return await next();

        try
        {
            return await next();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (FDRParseException ex)
        {
            ShowError(windowRequest, Format(ex));
        }
        catch (FlightPlanFunctionException ex)
        {
            // The message is short. The log has the details, for example why another plugin did not handle a request.
            if (ex.InnerException is not null)
                logger.LogWarning(ex, "{Request} failed", typeof(TRequest).Name);

            ShowError(windowRequest, ex.Message);
        }
        catch (Exception ex)
        {
            // An error that the controller cannot fix, for example a vatSys member that a vatSys update changed
            logger.LogError(ex, "{Request} failed", typeof(TRequest).Name);
            ShowError(windowRequest, ex.Message);
        }

        return default!;
    }

    void ShowError(IFlightPlanWindowRequest request, string message) =>
        messenger.Send(new FlightPlanWindowErrorMessage(request.WindowId, message));

    static string Format(FDRParseException ex) =>
        string.IsNullOrEmpty(ex.OffendingElement) ? ex.Cause : $"'{ex.OffendingElement}' : {ex.Cause}";
}
