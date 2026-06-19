using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using AURA.Core.Models;
using AURA.Core.Services;
using AURA.UI.Views;
using Hardcodet.Wpf.TaskbarNotification;
using Serilog;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Memory;
using Microsoft.SemanticKernel.Plugins.Memory;
using AURA.Core.Agent;

namespace AURA.UI;

public partial class App : Application
{
    private TaskbarIcon _taskbarIcon;
    private AvatarWindow _avatarWindow;
    private SettingsWindow? _settingsWindow;
    private AuraSettings _settings;
    private HotkeyService _hotkeyService;
    private IHost _host;
    private AuraAgent _agent;

    private void Application_Startup(object sender, StartupEventArgs e)
    {
        Log.Logger = new LoggerConfiguration()
            .WriteTo.File("aura_data/logs/aura-.log", rollingInterval: RollingInterval.Day)
            .CreateLogger();

        Log.Information("A.U.R.A. starting up...");

        LoadSettings();

        // Tray icon
        _taskbarIcon = (TaskbarIcon)FindResource("TrayIcon");

        // Avatar window
        _avatarWindow = new AvatarWindow();
        _avatarWindow.Show();

        // Hotkey setup
        var helper = new WindowInteropHelper(_avatarWindow);
        _hotkeyService = new HotkeyService(helper.Handle);
        _hotkeyService.Register(_settings.Hotkey);
        _hotkeyService.HotkeyPressed += OnHotkeyPressed;

        // Register window message hook for hotkey
        HwndSource.FromHwnd(helper.Handle)?.AddHook(_hotkeyService.HandleWindowMessage);

        InitializeHostAndAgent();
    }

    private async void InitializeHostAndAgent()
    {
        _host = Host.CreateDefaultBuilder()
            .ConfigureServices((context, services) =>
            {
                // Core
                services.AddSingleton<AuraSettings>(_settings);
                
                var dbContext = new AURA.Core.Database.AuraDbContext("aura_data/aura.db");
                dbContext.Initialize();
                services.AddSingleton(dbContext);
                
                services.AddSingleton<AURA.Core.Memory.ConversationStore>();
                
                // Plugins
                services.AddTransient<AURA.Plugins.Core.FileSystemPlugin>();
                services.AddTransient<AURA.Plugins.Core.ProcessPlugin>();
                services.AddTransient<AURA.Plugins.Core.SystemInfoPlugin>();
                services.AddTransient<AURA.Plugins.Core.ClipboardPlugin>();
                services.AddTransient<AURA.Plugins.Core.WebSearchPlugin>();
                services.AddTransient<AURA.Plugins.Core.WindowManagerPlugin>();
                services.AddTransient<AURA.Plugins.Core.ScreenCapturePlugin>();

                // Semantic Kernel
                services.AddSingleton<Kernel>(sp =>
                {
                    var builder = Kernel.CreateBuilder();
                    var httpClient = new System.Net.Http.HttpClient { BaseAddress = new Uri(_settings.Llm.Primary.Endpoint) };
                    builder.AddOpenAIChatCompletion(_settings.Llm.Primary.ModelId, "lm-studio", httpClient: httpClient);
                    
                    builder.Plugins.AddFromObject(sp.GetRequiredService<AURA.Plugins.Core.FileSystemPlugin>(), "FileSystem");
                    builder.Plugins.AddFromObject(sp.GetRequiredService<AURA.Plugins.Core.ProcessPlugin>(), "Process");
                    builder.Plugins.AddFromObject(sp.GetRequiredService<AURA.Plugins.Core.SystemInfoPlugin>(), "SystemInfo");
                    builder.Plugins.AddFromObject(sp.GetRequiredService<AURA.Plugins.Core.ClipboardPlugin>(), "Clipboard");
                    builder.Plugins.AddFromObject(sp.GetRequiredService<AURA.Plugins.Core.WebSearchPlugin>(), "WebSearch");
                    builder.Plugins.AddFromObject(sp.GetRequiredService<AURA.Plugins.Core.WindowManagerPlugin>(), "WindowManager");
                    builder.Plugins.AddFromObject(sp.GetRequiredService<AURA.Plugins.Core.ScreenCapturePlugin>(), "ScreenCapture");
                    
                    // Note: Volatile memory is used for current session. 
                    // Persistent SQLite memory requires an embedding model.
#pragma warning disable SKEXP0001
#pragma warning disable SKEXP0003
#pragma warning disable SKEXP0011
#pragma warning disable SKEXP0050
#pragma warning disable SKEXP0052
                    var memoryBuilder = new MemoryBuilder();
                    var memoryStore = new VolatileMemoryStore();
                    memoryBuilder.WithMemoryStore(memoryStore);
                    // memoryBuilder.WithOpenAITextEmbeddingGeneration("text-embedding-nomic", "lm-studio", httpClient: httpClient);
                    // ISemanticTextMemory memory = memoryBuilder.Build();
                    // builder.Plugins.AddFromObject(new TextMemoryPlugin(memory), "TextMemory");
#pragma warning restore SKEXP0001
#pragma warning restore SKEXP0003
#pragma warning restore SKEXP0011
#pragma warning restore SKEXP0050
#pragma warning restore SKEXP0052

                    return builder.Build();
                });

                // Agent
                services.AddSingleton<AuraAgent>();
            })
            .Build();

        await _host.StartAsync();

        _agent = _host.Services.GetRequiredService<AuraAgent>();
        _agent.Initialize();
        
        _agent.StateChanged += state => 
        {
            // Dispatcher.Invoke(async () => await _avatarWindow.Bridge.SetStateAsync((AURA.UI.Controls.AvatarState)state));
        };
        
        _agent.TokenReceived += token => 
        {
            // Dispatcher.Invoke(async () => await _avatarWindow.Bridge.PulseAsync());
        };
        
        _avatarWindow.ChatControl.OnUserSubmit += async (s, text) =>
        {
            _avatarWindow.ChatControl.AddMessage(new ChatMessage { Role = "user", Content = text });
            var response = await Task.Run(() => _agent.ProcessMessageAsync(text));
            _avatarWindow.ChatControl.AddMessage(new ChatMessage { Role = "assistant", Content = response });
        };
    }

    private void OnHotkeyPressed()
    {
        // Toggle UI visibility or state
        if (_avatarWindow.Visibility == Visibility.Visible)
        {
            _avatarWindow.Visibility = Visibility.Hidden;
        }
        else
        {
            _avatarWindow.Visibility = Visibility.Visible;
            _avatarWindow.Activate();
        }
    }

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        if (_settingsWindow == null || !_settingsWindow.IsLoaded)
        {
            _settingsWindow = new SettingsWindow(_settings);
            _settingsWindow.Show();
        }
        else
        {
            _settingsWindow.Activate();
        }
    }

    private void TrayIcon_DoubleClick(object sender, RoutedEventArgs e)
    {
        OnHotkeyPressed();
    }

    private async void Exit_Click(object sender, RoutedEventArgs e)
    {
        Log.Information("A.U.R.A. shutting down...");
        _hotkeyService?.Dispose();
        _taskbarIcon?.Dispose();
        SaveSettings();

        if (_host != null)
        {
            await _host.StopAsync();
            _host.Dispose();
        }

        Shutdown();
    }

    private void LoadSettings()
    {
        if (File.Exists("appsettings.json"))
        {
            try
            {
                var json = File.ReadAllText("appsettings.json");
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("Aura", out var auraElement))
                {
                    _settings = JsonSerializer.Deserialize<AuraSettings>(auraElement.GetRawText()) ?? new AuraSettings();
                }
                else
                {
                    _settings = new AuraSettings();
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to load settings");
                _settings = new AuraSettings();
            }
        }
        else
        {
            _settings = new AuraSettings();
        }
    }

    private void SaveSettings()
    {
        try
        {
            var options = new JsonSerializerOptions { WriteIndented = true };
            var root = new { Aura = _settings };
            File.WriteAllText("appsettings.json", JsonSerializer.Serialize(root, options));
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to save settings");
        }
    }
}
