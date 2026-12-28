using System.IO;
using System.Windows.Forms;
using CommunityToolkit.Mvvm.Messaging;
using EurocatFlightPlanWindow.Behaviours;
using EurocatFlightPlanWindow.Contracts;
using EurocatFlightPlanWindow.Messages;
using EurocatFlightPlanWindow.Settings;
using EurocatFlightPlanWindow.VatSys;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using vatsys;
using vatsys.Plugin;
using VatSysExtensions.Core;
using VatSysExtensions.Core.Infrastructure;
using VatSysExtensions.Hosting;
using VatSysExtensions.MediatR;
using VatSysExtensions.Messaging;
using VatSysExtensions.Windows;

namespace EurocatFlightPlanWindow;

/// <summary>
/// Shows a Flight Plan Window with the layout of the Eurocat window in place of the vatSys Flight Plan Window. The
/// vatSys Extension Host starts and stops it while vatSys runs.
/// </summary>
public class Extension : IExtension
{
#if DEBUG
    public const string Name = "Eurocat Flight Plan Window - Debug";
#else
    public const string Name = "Eurocat Flight Plan Window";
#endif

    /// <summary>
    /// The name that other plugins use to send messages to this extension.
    /// Should be the same as the ID in extension.json.
    /// </summary>
    public const string MailboxName = "xyz.actuallyleviticus.flight-plan-window";

    // The text of the item in the vatSys Settings menu that selects the Flight Plan Window of this extension
    const string SettingsItemText = "Eurocat Flight Plan Window";

    // The actions that undo things performed during startup, in the opposite sequence of the startup
    readonly Stack<Action> _stopActions = new();

    IErrorWindow _errorWindow = null!;
    IMediator _mediator = null!;
    ILogger<Extension> _logger = null!;

    // The service collection already contains the logging services and ExtensionContext
    public void ConfigureExtension(IServiceCollection services, ExtensionContext context)
    {
        services
            // Write logs to a file in the vatSys Files folder, with a new file each day
            .AddLogging(logging => logging.AddFile(Path.Combine(Helpers.GetFilesFolder(), "EurocatFlightPlanWindow-{Date}.log")))
            .AddErrorWindow(Name)
            .AddTimeProvider()
            .AddWindowManager()
            .AddPluginMessenger(MailboxName)
            .AddMediatR(c => c
                .RegisterServicesFromAssemblyContaining<Extension>()
                .AddOpenBehavior(typeof(FlightPlanWindowErrorBehaviour<,>)))
            // Sends the messages from the handlers and vatSys to the view models. Each start has its own messenger.
            .AddSingleton<IMessenger, WeakReferenceMessenger>()
            .AddSingleton<FlightPlanWindowSettings>()
            .AddSingleton<FlightPlanWindowSelection>()
            .AddSingleton<VatSysEventBridge>();
    }

    public Task StartAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken)
    {
        _errorWindow = serviceProvider.GetRequiredService<IErrorWindow>();
        _mediator = serviceProvider.GetRequiredService<IMediator>();
        _logger = serviceProvider.GetRequiredService<ILogger<Extension>>();

        var messenger = serviceProvider.GetRequiredService<IMessenger>();
        var selection = serviceProvider.GetRequiredService<FlightPlanWindowSelection>();

        // Send the vatSys events to the windows
        var eventBridge = serviceProvider.GetRequiredService<VatSysEventBridge>();
        eventBridge.Start(serviceProvider.GetRequiredService<IVatSysEvents>());
        _stopActions.Push(eventBridge.Stop);

        // Open the window of this extension in place of the vatSys window
        try
        {
            FlightPlanWindowPatches.Apply(_mediator, selection, _errorWindow);
            _stopActions.Push(FlightPlanWindowPatches.Remove);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Cannot patch the vatSys Flight Plan Window");
            _errorWindow.Show($"Cannot replace the vatSys Flight Plan Window. The vatSys window shows. {ex.Message}");
        }

        // CRTE takes the clicks on the ASD while it enters a route
        try
        {
            GraphicRouteEntry.Apply(_errorWindow);
            _stopActions.Push(GraphicRouteEntry.Remove);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Cannot patch the ASD for CRTE");
            _errorWindow.Show($"CRTE is not available. {ex.Message}");
        }

        AddSettingsMenuItem(selection, messenger, serviceProvider.GetRequiredService<IGuiInvoker>());

        // Other plugins (for example, the Eurocat Menus plugin) select the Flight Plan Window with a message that has
        // no content. Make sure you add all the handlers here before you start the messenger.
        var pluginMessenger = serviceProvider.GetRequiredService<IPluginMessenger>();
        var toggleSubscription = pluginMessenger.Subscribe(
            FlightPlanWindowMessages.Toggle,
            (_, ct) => _mediator.Send(new ToggleFlightPlanWindowRequest(), ct));
        _stopActions.Push(toggleSubscription.Dispose);

        // Connect the MediatR handlers that have [PluginMessageHandler] to the messages from other plugins
        var handlers = pluginMessenger.SubscribeHandlers(
            typeof(Extension).Assembly,
            _mediator,
            new JsonMessageSerializer());
        _stopActions.Push(handlers.Dispose);
        pluginMessenger.Start();

        // Tell the other plugins which window is selected, so that their buttons show it
        BroadcastSelection(pluginMessenger, selection.IsEurocatWindowEnabled);

        // Close the windows first when the extension stops, while the other services still run
        var windowManager = serviceProvider.GetRequiredService<WindowManager>();
        _stopActions.Push(windowManager.CloseAll);

        _logger.LogInformation("{Name} started", Name);
        return Task.CompletedTask;
    }

    // Undo all that StartAsync did.
    // After the extension is stopped, the extension host will dispose all services registered in IServiceProvider for
    // you, so the messenger closes its mailbox, etc.
    // Anything you've configured yourself, or anything non-IDisposable that needs to be undone should be done here.
    public Task StopAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken)
    {
        while (_stopActions.Count > 0)
        {
            try
            {
                _stopActions.Pop()();
            }
            catch (Exception ex)
            {
                // Undo the other steps, so that the old build does not run beside the next build
                _logger.LogError(ex, "Cannot undo a step of the start");
            }
        }

        return Task.CompletedTask;
    }

    // Selects the Flight Plan Window of this extension or the vatSys window, from the vatSys Settings menu. The check
    // mark shows if the window of this extension is selected.
    void AddSettingsMenuItem(FlightPlanWindowSelection selection, IMessenger messenger, IGuiInvoker guiInvoker)
    {
        var item = new ToolStripMenuItem(SettingsItemText) { Checked = selection.IsEurocatWindowEnabled };
        item.Click += (_, _) => ToggleSelection();

        MMI.AddCustomMenuItem(new CustomToolStripMenuItem(
            CustomToolStripMenuItemWindowType.Main,
            CustomToolStripMenuItemCategory.Settings,
            item));
        _stopActions.Push(() => item.Owner?.Items.Remove(item));

        // The selection can change on the thread of a plugin message
        messenger.Register<Extension, FlightPlanWindowSelectionChangedMessage>(
            this,
            (_, message) => guiInvoker.InvokeOnGUI(_ => item.Checked = message.IsEurocatWindowEnabled));
        _stopActions.Push(() => messenger.Unregister<FlightPlanWindowSelectionChangedMessage>(this));
    }

    // The menu item click occurs on the UI thread.
    // An exception that is not caught on the UI thread stops vatSys, so make sure you catch exceptions in any method
    // call from vatSys to your extension.
    async void ToggleSelection()
    {
        try
        {
            await _mediator.Send(new ToggleFlightPlanWindowRequest());
        }
        catch (Exception ex)
        {
            _errorWindow.Show($"Cannot select the Flight Plan Window: {ex.Message}");
        }
    }

    void BroadcastSelection(IPluginMessenger pluginMessenger, bool isEurocatWindowEnabled)
    {
        try
        {
            pluginMessenger.Broadcast(
                isEurocatWindowEnabled ? FlightPlanWindowMessages.Enabled : FlightPlanWindowMessages.Disabled);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Cannot send the selection of the Flight Plan Window to the other plugins");
        }
    }
}
