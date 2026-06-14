using System.Windows;
using System.Windows.Input;
using MultiAudioRouter.ViewModels;

namespace MultiAudioRouter;

/// <summary>
/// Main window code-behind. Contains only UI-specific event handlers;
/// all business logic lives in the ViewModel.
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Save settings and shut down the audio engine when the window closes.
    /// </summary>
    private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            vm.SaveSettings(Width, Height, Left, Top);
            vm.Shutdown();
        }
    }

    /// <summary>
    /// Allow saving a profile by pressing Enter in the profile name text box.
    /// </summary>
    private void ProfileNameBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is MainViewModel vm)
        {
            if (vm.SaveProfileCommand.CanExecute(null))
            {
                vm.SaveProfileCommand.Execute(null);
            }
        }
    }
}
