using System.Collections.ObjectModel;
using System.Windows.Controls;
using System.Windows.Input;
using AURA.Core.Models;

namespace AURA.UI.Views;

public partial class ChatOverlay : UserControl
{
    public event EventHandler<string>? OnUserSubmit;
    public ObservableCollection<ChatMessage> Messages { get; } = new();

    public ChatOverlay()
    {
        InitializeComponent();
        MessageList.ItemsSource = Messages;
    }

    public void AddMessage(ChatMessage message)
    {
        Dispatcher.Invoke(() => 
        {
            Messages.Add(message);
            ChatScrollViewer.ScrollToEnd();
        });
    }

    private void InputBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && !Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
        {
            e.Handled = true;
            SubmitMessage();
        }
    }

    private void SendBtn_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        SubmitMessage();
    }

    private void SubmitMessage()
    {
        if (!string.IsNullOrWhiteSpace(InputBox.Text))
        {
            OnUserSubmit?.Invoke(this, InputBox.Text);
            InputBox.Text = string.Empty;
        }
    }
}
