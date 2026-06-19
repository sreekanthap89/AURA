using AURA.Core.Database;
using AURA.Core.LLM;
using AURA.Core.Memory;
using AURA.Core.Models;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using Serilog;

namespace AURA.Core.Agent;

/// <summary>
/// The central AI agent orchestrator for A.U.R.A.
/// Manages the think → act → observe loop using Semantic Kernel.
/// </summary>
public sealed class AuraAgent
{
    private readonly Kernel _kernel;
    private readonly ConversationStore _conversationStore;
    private readonly AuraSettings _settings;
    private Conversation? _activeConversation;

    /// <summary>Fires when the agent's state changes (for avatar animation).</summary>
    public event Action<AgentState>? StateChanged;

    /// <summary>Fires for each streamed token (for avatar pulse sync).</summary>
    public event Action<string>? TokenReceived;

    /// <summary>Fires when a tool is being invoked.</summary>
    public event Action<string>? ToolInvoked;

    public AuraAgent(Kernel kernel, ConversationStore conversationStore, AuraSettings settings)
    {
        _kernel = kernel;
        _conversationStore = conversationStore;
        _settings = settings;
    }

    /// <summary>
    /// Initializes the agent, loading the last active conversation or creating a new one.
    /// </summary>
    public void Initialize()
    {
        _activeConversation = _conversationStore.GetLastActiveConversation()
                              ?? _conversationStore.CreateConversation("Welcome");

        Log.Information("Agent initialized. Active conversation: {ConvId} ({Title})",
            _activeConversation.Id, _activeConversation.Title);
    }

    /// <summary>
    /// Processes a user message through the full agent loop:
    /// Context Assembly → LLM Routing → Tool Loop → Post-Processing
    /// </summary>
    public async Task<string> ProcessMessageAsync(string userMessage, CancellationToken ct = default)
    {
        if (_activeConversation is null)
            Initialize();

        StateChanged?.Invoke(AgentState.Thinking);

        // 1. Save user message
        _conversationStore.AddMessage(_activeConversation!.Id, "user", userMessage);

        // 2. Build chat history
        var history = new ChatHistory();
        history.AddSystemMessage(AgentConfig.SystemPrompt);

        // Load recent messages for context
        var recentMessages = _conversationStore.GetMessages(_activeConversation.Id, limit: 20);
        foreach (var msg in recentMessages)
        {
            switch (msg.Role)
            {
                case "user":
                    history.AddUserMessage(msg.Content);
                    break;
                case "assistant":
                    history.AddAssistantMessage(msg.Content);
                    break;
                case "system":
                    history.AddSystemMessage(msg.Content);
                    break;
            }
        }

        // 3. Configure auto function calling
        var executionSettings = new OpenAIPromptExecutionSettings
        {
            FunctionChoiceBehavior = FunctionChoiceBehavior.Auto(),
            Temperature = 0.7,
        };

        // 4. Execute with streaming
        var chatService = _kernel.GetRequiredService<IChatCompletionService>();

        try
        {
            StateChanged?.Invoke(AgentState.Thinking);

            var response = new System.Text.StringBuilder();

            await foreach (var chunk in chatService.GetStreamingChatMessageContentsAsync(
                history, executionSettings, _kernel, ct))
            {
                if (chunk.Content is not null)
                {
                    response.Append(chunk.Content);

                    // Fire token event for avatar pulse sync
                    StateChanged?.Invoke(AgentState.Speaking);
                    TokenReceived?.Invoke(chunk.Content);
                }
            }

            var responseText = response.ToString();

            // 5. Save assistant response
            _conversationStore.AddMessage(_activeConversation.Id, "assistant", responseText);

            StateChanged?.Invoke(AgentState.Idle);

            Log.Information("Agent response generated ({Length} chars) for conversation {ConvId}",
                responseText.Length, _activeConversation.Id);

            return responseText;
        }
        catch (Exception ex)
        {
            StateChanged?.Invoke(AgentState.Error);
            Log.Error(ex, "Agent processing failed");
            return $"I'm sorry, I encountered an error: {ex.Message}";
        }
    }

    /// <summary>
    /// Creates a new conversation session.
    /// </summary>
    public Conversation NewConversation(string title = "New Conversation")
    {
        _activeConversation = _conversationStore.CreateConversation(title);
        Log.Information("New conversation created: {Id}", _activeConversation.Id);
        return _activeConversation;
    }

    public Conversation? ActiveConversation => _activeConversation;
}

/// <summary>
/// Avatar animation states driven by the agent loop.
/// </summary>
public enum AgentState
{
    Idle,       // Spear formation
    Listening,  // Wave formation
    Thinking,   // Core formation (spinning sphere)
    Speaking,   // Pulse formation (traveling rings)
    Executing,  // Core formation (amber — tool/script running)
    Error       // Red flash + shake
}
