using System.Windows;
using AURA.Core.Models;

namespace AURA.UI.Views;

public partial class SettingsWindow : Window
{
    private AuraSettings _settings;

    public SettingsWindow(AuraSettings settings)
    {
        InitializeComponent();
        _settings = settings;

        EndpointTextBox.Text = _settings.Llm.Primary.Endpoint;
        ModelTextBox.Text = _settings.Llm.Primary.ModelId;
        HotkeyTextBox.Text = _settings.Hotkey;
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        _settings.Llm.Primary.Endpoint = EndpointTextBox.Text;
        _settings.Llm.Primary.ModelId = ModelTextBox.Text;
        _settings.Hotkey = HotkeyTextBox.Text;
        
        Close();
    }
}
