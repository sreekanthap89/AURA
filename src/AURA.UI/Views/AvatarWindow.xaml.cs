using System.IO;
using System.Windows;
using System.Windows.Input;
using AURA.UI.Controls;

namespace AURA.UI.Views;

public partial class AvatarWindow : Window
{
    public AvatarBridge Bridge { get; private set; }
    public ChatOverlay ChatControl => ChatUI;

    public AvatarWindow()
    {
        InitializeComponent();
        Bridge = new AvatarBridge(AvatarView);
        Loaded += AvatarWindow_Loaded;
    }

    private async void AvatarWindow_Loaded(object sender, RoutedEventArgs e)
    {
        var env = await Microsoft.Web.WebView2.Core.CoreWebView2Environment.CreateAsync(null, Path.Combine(Path.GetTempPath(), "AURA_WebView2"));
        await AvatarView.EnsureCoreWebView2Async(env);
        
        // Setup local folder mapping to avoid CORS issues for ES modules and fetch()
        var avatarFolderPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Avatar");
        AvatarView.CoreWebView2.SetVirtualHostNameToFolderMapping("aura.local", avatarFolderPath, Microsoft.Web.WebView2.Core.CoreWebView2HostResourceAccessKind.Allow);
        
        AvatarView.Source = new Uri("http://aura.local/index.html");
    }

    private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }
}
