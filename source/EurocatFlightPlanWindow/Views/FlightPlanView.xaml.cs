using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using EurocatFlightPlanWindow.ViewModels;
using VatSysExtensions.Controls;

namespace EurocatFlightPlanWindow.Views;

/// <summary>
/// A Flight Plan Window with the layout of the Eurocat window.
/// </summary>
/// <remarks>
/// The view model has the state, and sends the functions to their handlers. This class only does what the view model
/// cannot do with bindings: it gives the keyboard focus to the fields, and connects the scroll bars of the
/// multi-line fields.
/// </remarks>
public partial class FlightPlanView : UserControl
{
    public FlightPlanView(FlightPlanViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;

        foreach (var field in viewModel.Fields)
        {
            field.FocusRequested += (_, _) => OnInput(() => FocusField(field));
            field.SelectAllRequested += (_, _) => OnInput(() => FindTextBox(this, field)?.SelectAll());
            field.PropertyChanged += (_, e) => OnFieldPropertyChanged(field, e);
        }

        Loaded += (_, _) =>
        {
            ConnectScrollBar(RteBox, RteScrollBar);
            ConnectScrollBar(OtherBox, OtherScrollBar);
        };
    }

    // The field must be shown before its text box can get the keyboard focus (the function fields are only made when
    // a function shows them). Thus, do the focus changes after the layout.
    void OnInput(Action action) => Dispatcher.BeginInvoke(DispatcherPriority.Input, action);

    void FocusField(FieldViewModel field)
    {
        if (field.IsEditable && FindTextBox(this, field) is { } box)
            Keyboard.Focus(box);
    }

    // When a field stops being editable while the user types in it, the focus goes to the view. Then Enter and Escape
    // still work.
    void OnFieldPropertyChanged(FieldViewModel field, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(FieldViewModel.IsEditable) &&
            !field.IsEditable &&
            FindTextBox(this, field) is { IsKeyboardFocusWithin: true })
        {
            Focus();
        }
    }

    // The text boxes bind to the fields through their DataContext. The function fields come from a template, and
    // change when the function changes. Thus, search the visual tree each time.
    static TextBox? FindTextBox(DependencyObject parent, FieldViewModel field)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is TextBox box)
            {
                if (ReferenceEquals(box.DataContext, field))
                    return box;

                // A text box has no other text boxes in it
                continue;
            }

            if (FindTextBox(child, field) is { } found)
                return found;
        }

        return null;
    }

    // The scroll bar controls the scroll viewer in the template of the text box
    static void ConnectScrollBar(TextBox box, CustomScrollBar scrollBar)
    {
        box.ApplyTemplate();
        if (box.Template?.FindName("PART_ContentHost", box) is ScrollViewer scrollViewer)
            scrollBar.ScrollViewer = scrollViewer;
    }
}
