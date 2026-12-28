using CommunityToolkit.Mvvm.Messaging;
using EurocatFlightPlanWindow.Contracts;
using EurocatFlightPlanWindow.FlightPlans;
using EurocatFlightPlanWindow.ViewModels;
using EurocatFlightPlanWindow.Views;
using MediatR;
using VatSysExtensions.Core;
using VatSysExtensions.Windows;

namespace EurocatFlightPlanWindow.Handlers;

public class OpenFlightPlanWindowHandler(
    WindowManager windowManager,
    IMediator mediator,
    IMessenger messenger,
    IErrorWindow errorWindow,
    TimeProvider timeProvider)
    : IRequestHandler<OpenFlightPlanWindowRequest>
{
    const string Title = "FLIGHT PLAN WINDOW";

    public Task Handle(OpenFlightPlanWindowRequest request, CancellationToken cancellationToken)
    {
        var fdr = FlightPlanLookup.Find(request.Callsign);

        // Each window has its own key, so that more than one window can be open, the same as the vatSys window
        var windowId = Guid.NewGuid();

        // The window manager opens the window on the UI thread. On the UI thread, the window is open when Open returns.
        windowManager.Open(
            WindowKeys.FlightPlanWindow(windowId),
            Title,
            windowHandle => new FlightPlanView(
                new FlightPlanViewModel(windowId, fdr, windowHandle, mediator, messenger, errorWindow, timeProvider)),
            new WindowOptions());

        return Task.CompletedTask;
    }
}
