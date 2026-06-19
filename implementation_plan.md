# A.U.R.A. — Automated User Response Agent

> A modular, high-performance Jarvis-like desktop AI agent built in C# / .NET 10.
> Answers any query, executes commands, controls Windows, writes code, searches the web, and remembers everything.

---

## Architecture Overview

```mermaid
graph TB
    subgraph "Presentation Layer"
        UI["AURA.UI (WPF)\nOverlay + System Tray\nGlobal Hotkey"]
        AV["Particle Avatar\nWebView2 + Three.js\n4 States: Spear·Wave·Core·Pulse"]
    end

    subgraph "Orchestration Layer"
        CORE["AURA.Core\nSemantic Kernel 1.77\nAgent Loop\nSmart LLM Router"]
        MEM["Memory Engine\nConversation Store\nRAG Vector Search\nKnowledge Graph"]
    end

    subgraph "Brain Layer — Multi-Provider"
        LMS["LM Studio (Local)\nhttp://localhost:1234/v1\n⬆ Primary / Fast"]
        CLOUD["Cloud Fallback\nOpenAI · Gemini · Claude\n⬆ Complex / Overflow"]
    end

    subgraph "Data Layer"
        DB["SQLite (WAL)\nConversations · App Index\nSettings · Tool Audit\nScript Cache"]
        VS["Vector Store (SQLite)\nSemantic Embeddings\nDocument Chunks\nKnowledge Nodes"]
    end

    subgraph "Plugin Layer — Hot-Pluggable"
        direction LR
        P1["FileSystem"]
        P2["Process & Apps"]
        P3["ScreenCapture"]
        P4["SystemInfo"]
        P5["Clipboard"]
        P6["WebSearch"]
        P7["WindowsSettings"]
        P8["PythonEngine"]
        P9["FileAnalyzer"]
        P10["CodeGenerator"]
        P11["WindowManager"]
        PN["...Drop-in .dll"]
    end

    UI <-->|Events / Streaming| CORE
    UI <-->|State Commands| AV
    CORE <-->|IChatCompletion| LMS
    CORE -.->|Fallback / Escalation| CLOUD
    CORE <-->|Read/Write| DB
    CORE <-->|Embed/Search/Graph| MEM
    MEM <--> DB
    MEM <--> VS
    CORE -->|Auto Function Call| P1 & P2 & P3 & P4 & P5 & P6 & P7 & P8 & P9 & P10 & P11 & PN
```

---

## Tech Stack

| Concern | Technology | Why |
|:---|:---|:---|
| Runtime | **.NET 10** (10.0.300) | Latest SDK on machine |
| UI | **WPF** (.NET 10) | Best transparent overlay + animation support |
| Avatar Renderer | **WebView2 + Three.js** | GPU-accelerated 3D particle system in WPF |
| 3D Engine | **Three.js r170+** | Shader-based particle morphing, bloom, glow |
| AI Orchestration | **Semantic Kernel 1.77** | Plugin system, auto function calling, memory, filters |
| LLM (Primary) | **LM Studio** (OpenAI-compat) | 100% local, swap models freely |
| LLM (Fallback) | **OpenAI / Gemini / Claude** | Smart escalation for complex tasks |
| Database | **SQLite** (WAL mode) | Embedded, zero-config, high perf |
| Vector Memory | **SK SQLite Connector** | Persistent semantic search, no Docker |
| Knowledge Graph | **In-process SQLite graph** | Lightweight entity-relationship store |
| Web Search | **SK Web Plugin** (Bing/Google) | RAG grounding for live data |
| Python Engine | **System.Diagnostics.Process** | Isolated script execution + caching |
| Screen Capture | **Windows.Graphics.Capture** | GPU-accelerated, low memory |
| System Tray | **H.NotifyIcon.WPF** | Battle-tested tray icon |
| Win32 Interop | **CsWin32** | Compile-time safe P/Invoke |
| Volume/Audio | **AudioSwitcher.AudioApi** | System volume control |
| Serialization | **System.Text.Json** | Fastest .NET JSON |
| Logging | **Serilog** | Structured, lightweight |
| DI | **MS.Extensions.DI** | Standard .NET |

---

## Solution Structure

```
D:\DEV\C#\AI\Assist\AURA\
├── AURA.sln
├── src/
│   ├── AURA.UI/                          # WPF Application (entry point)
│   │   ├── App.xaml / App.xaml.cs         # Bootstrap, DI, tray, single-instance
│   │   ├── Views/
│   │   │   ├── AvatarWindow.xaml          # ★ Borderless transparent WebView2 host
│   │   │   ├── ChatOverlay.xaml           # Glassmorphism chat panel
│   │   │   └── SettingsWindow.xaml        # LLM config, hotkey, providers
│   │   ├── Controls/
│   │   │   └── AvatarBridge.cs            # ★ C# ↔ JS interop for state changes
│   │   ├── Avatar/                        # ★ Three.js particle system (web assets)
│   │   │   ├── index.html                 # WebView2 entry point
│   │   │   ├── avatar.js                  # Main Three.js scene + particle engine
│   │   │   ├── shaders/
│   │   │   │   ├── particle.vert          # GLSL vertex shader (morphing)
│   │   │   │   └── particle.frag          # GLSL fragment shader (glow)
│   │   │   ├── formations/
│   │   │   │   ├── spear.js               # Idle: vertical spear point cloud
│   │   │   │   ├── wave.js                # Listening: audio equalizer spread
│   │   │   │   ├── core.js                # Thinking: dense spinning sphere
│   │   │   │   └── pulse.js               # Speaking: spear + traveling rings
│   │   │   └── effects/
│   │   │       ├── bloom.js               # UnrealBloomPass setup
│   │   │       ├── rings.js               # Holographic orbiting rings
│   │   │       └── particles.js           # Ambient floating particle dust
│   │   ├── Converters/
│   │   ├── Assets/
│   │   │   └── aura_icon.ico
│   │   └── AURA.UI.csproj
│   │
│   ├── AURA.Core/                         # Class Library — the brain
│   │   ├── Agent/
│   │   │   ├── AuraAgent.cs               # Main agent loop (SK + auto function calling)
│   │   │   ├── AgentConfig.cs             # System prompt, max depth, context window
│   │   │   └── LlmRouter.cs              # ★ Smart routing: local → cloud fallback
│   │   ├── LLM/
│   │   │   ├── LmStudioProvider.cs        # Local LLM via OpenAI-compat endpoint
│   │   │   ├── CloudProviderFactory.cs    # Register OpenAI / Gemini / Claude
│   │   │   └── ProviderHealthCheck.cs     # Connectivity + latency monitoring
│   │   ├── Memory/
│   │   │   ├── ConversationStore.cs       # SQLite conversation CRUD
│   │   │   ├── SemanticMemory.cs          # Vector embeddings for RAG recall
│   │   │   ├── KnowledgeGraph.cs          # ★ Entity-relationship graph in SQLite
│   │   │   └── AppIndexer.cs              # Installed apps scan + fuzzy search
│   │   ├── Services/
│   │   │   ├── ScreenCaptureService.cs    # GPU-accelerated capture
│   │   │   ├── HotkeyService.cs           # Global Ctrl+Space hook
│   │   │   ├── PythonRuntime.cs           # ★ Python script execution engine
│   │   │   └── ScriptCacheService.cs      # ★ Cache & reuse generated scripts
│   │   ├── Models/
│   │   │   ├── ChatMessage.cs
│   │   │   ├── AppEntry.cs
│   │   │   ├── KnowledgeNode.cs           # Entity + relationships
│   │   │   ├── ScriptEntry.cs             # Cached python script metadata
│   │   │   └── AuraSettings.cs
│   │   ├── Database/
│   │   │   ├── AuraDbContext.cs            # SQLite schema + all tables
│   │   │   └── DbInitializer.cs           # First-run setup + migrations
│   │   └── AURA.Core.csproj
│   │
│   └── AURA.Plugins/                      # Class Library — modular tools
│       ├── Core/                           # Built-in essential plugins
│       │   ├── FileSystemPlugin.cs         # Read / write / search / analyze files
│       │   ├── ProcessPlugin.cs            # Launch apps, run commands, kill procs
│       │   ├── SystemInfoPlugin.cs         # CPU, RAM, disk, battery, time
│       │   ├── ClipboardPlugin.cs          # Read/write clipboard
│       │   ├── WindowPlugin.cs             # Active window info
│       │   └── WebSearchPlugin.cs          # ★ Live web search via Bing/Google
│       ├── Advanced/                       # Power user plugins
│       │   ├── WindowsSettingsPlugin.cs    # ★ Volume, brightness, dark mode, etc.
│       │   ├── PythonPlugin.cs             # ★ Generate + run Python on-the-fly
│       │   ├── FileAnalyzerPlugin.cs       # ★ Summarize, extract, parse any file
│       │   ├── CodeGeneratorPlugin.cs      # ★ Create files (C#, Python, JSON, etc.)
│       │   └── RegistryPlugin.cs           # ★ Safe registry read/write
│       ├── Interfaces/
│       │   └── IPluginMetadata.cs          # For dynamic plugin discovery
│       └── AURA.Plugins.csproj
│
├── scripts/                               # ★ Auto-generated Python scripts cache
│   └── .gitkeep
│
├── tests/
│   ├── AURA.Core.Tests/
│   └── AURA.Plugins.Tests/
│
├── appsettings.json                       # Default configuration
└── docs/
    └── README.md
```

---

## Proposed Changes (Detailed)

### Phase 1 — Foundation & Solution Setup

#### [NEW] [AURA.sln](file:///d:/DEV/C%23/AI/Assist/AURA/AURA.sln)
Create .NET solution with 3 projects + 2 test projects, configured project references.

#### [NEW] [AURA.Core.csproj](file:///d:/DEV/C%23/AI/Assist/AURA/src/AURA.Core/AURA.Core.csproj)
```xml
<!-- Key NuGet packages -->
Microsoft.SemanticKernel (1.77.0)
Microsoft.SemanticKernel.Connectors.OpenAI
Microsoft.SemanticKernel.Plugins.Web
Microsoft.SemanticKernel.Connectors.Sqlite
Microsoft.Data.Sqlite
AudioSwitcher.AudioApi.CoreAudio
Serilog + Serilog.Sinks.File
```

#### [NEW] [AURA.UI.csproj](file:///d:/DEV/C%23/AI/Assist/AURA/src/AURA.UI/AURA.UI.csproj)
```xml
H.NotifyIcon.Wpf
Microsoft.Windows.CsWin32
Microsoft.Web.WebView2           <!-- GPU-accelerated avatar renderer -->
```

#### [NEW] [AURA.Plugins.csproj](file:///d:/DEV/C%23/AI/Assist/AURA/src/AURA.Plugins/AURA.Plugins.csproj)
```xml
Microsoft.SemanticKernel.Abstractions  <!-- Only abstractions — zero bloat -->
```

#### [NEW] [appsettings.json](file:///d:/DEV/C%23/AI/Assist/AURA/appsettings.json)
All configuration in one place:
```json
{
  "Aura": {
    "Llm": {
      "Primary": { "Provider": "LmStudio", "Endpoint": "http://localhost:1234/v1", "ModelId": "auto" },
      "Fallback": [
        { "Provider": "OpenAI", "ModelId": "gpt-4o-mini", "ApiKey": "" },
        { "Provider": "Gemini", "ModelId": "gemini-2.0-flash", "ApiKey": "" },
        { "Provider": "Claude", "ModelId": "claude-sonnet-4-20250514", "ApiKey": "" }
      ],
      "EscalationPolicy": "auto"
    },
    "Hotkey": "Ctrl+Space",
    "Database": { "Path": "aura.db" },
    "Scripts": { "CachePath": "./scripts", "PythonPath": "python" },
    "WebSearch": { "Provider": "Bing", "ApiKey": "" }
  }
}
```

---

### Phase 2 — Multi-LLM Brain with Smart Routing

#### [NEW] [LmStudioProvider.cs](file:///d:/DEV/C%23/AI/Assist/AURA/src/AURA.Core/LLM/LmStudioProvider.cs)
- Registers `AddOpenAIChatCompletion` → `http://localhost:1234/v1`
- Auto-detects loaded model name from LM Studio `/v1/models` endpoint
- Connection health check on startup

#### [NEW] [CloudProviderFactory.cs](file:///d:/DEV/C%23/AI/Assist/AURA/src/AURA.Core/LLM/CloudProviderFactory.cs)
- Registers multiple cloud providers with unique `serviceId`s
- Only registers providers with non-empty API keys
- Uses SK's `AddOpenAIChatCompletion` (OpenAI), `AddGoogleAIGeminiChatCompletion` (Gemini)

#### [NEW] [LlmRouter.cs](file:///d:/DEV/C%23/AI/Assist/AURA/src/AURA.Core/Agent/LlmRouter.cs)
**The smart brain switcher.** Implements `IAIServiceSelector`:

```
Routing Logic:
┌─────────────────────────────────────────────────┐
│  1. Try LOCAL LM Studio (primary)               │
│     ├─ If server unreachable → go to 2          │
│     ├─ If response quality low → go to 2        │
│     └─ If task requires web/vision → go to 2    │
│                                                   │
│  2. Try CLOUD providers (ordered fallback)       │
│     ├─ OpenAI → Gemini → Claude                 │
│     ├─ Circuit breaker per provider              │
│     └─ If all fail → graceful error message      │
└─────────────────────────────────────────────────┘
```

**Escalation triggers:**
- Local LLM is offline or unresponsive
- Task is tagged as "complex" (vision, multi-step code gen, long context)
- User explicitly requests cloud model (`/use gpt-4o`)
- Function calling failure (local model doesn't support tool use reliably)
- Response confidence is low (parsed from model output heuristics)

#### [NEW] [ProviderHealthCheck.cs](file:///d:/DEV/C%23/AI/Assist/AURA/src/AURA.Core/LLM/ProviderHealthCheck.cs)
- Background timer pings each provider every 60s
- Tracks latency, error rate, availability
- Feeds data to `LlmRouter` for routing decisions

---

### Phase 3 — Database, Memory, RAG & Knowledge Graph

#### [NEW] [AuraDbContext.cs](file:///d:/DEV/C%23/AI/Assist/AURA/src/AURA.Core/Database/AuraDbContext.cs)

**Complete schema (SQLite, WAL mode):**

| Table | Columns | Purpose |
|:---|:---|:---|
| `Conversations` | id, title, created_at, updated_at, message_count, summary | Session metadata |
| `Messages` | id, conversation_id, role, content, timestamp, token_count, tool_calls_json | Full chat history |
| `AppIndex` | id, name, path, icon_path, last_launched, launch_count, category | Installed apps registry |
| `Settings` | key, value, updated_at | Persistent key-value store |
| `ToolExecutions` | id, tool_name, input_json, output_json, duration_ms, success, timestamp | Plugin audit trail |
| `ScriptCache` | id, name, description, language, file_path, created_at, last_used, use_count, tags | ★ Reusable generated scripts |
| `KnowledgeNodes` | id, entity, entity_type, content, embedding_id, created_at | ★ Knowledge graph entities |
| `KnowledgeEdges` | id, source_id, target_id, relationship, weight, created_at | ★ Entity relationships |

**Performance tuning:**
```sql
PRAGMA journal_mode = WAL;
PRAGMA synchronous = NORMAL;
PRAGMA temp_store = MEMORY;
PRAGMA cache_size = -8000;
PRAGMA mmap_size = 268435456;  -- 256MB memory-mapped I/O
```

#### [NEW] [ConversationStore.cs](file:///d:/DEV/C%23/AI/Assist/AURA/src/AURA.Core/Memory/ConversationStore.cs)
- Full CRUD for conversations and messages
- Auto-summarize conversations > 50 messages (uses LLM to compress)
- "Continue where we left off" — loads last active conversation on startup
- Search across all conversations by keyword

#### [NEW] [SemanticMemory.cs](file:///d:/DEV/C%23/AI/Assist/AURA/src/AURA.Core/Memory/SemanticMemory.cs)
- Uses `Microsoft.SemanticKernel.Connectors.Sqlite` vector store
- Embeds: conversation summaries, file contents, user preferences, tool outputs
- **RAG Pipeline:**
  1. User asks: "What did I say about the database migration last week?"
  2. Embed query → vector search → retrieve top-K relevant chunks
  3. Inject as context before the user's message
  4. LLM synthesizes answer with memory context

#### [NEW] [KnowledgeGraph.cs](file:///d:/DEV/C%23/AI/Assist/AURA/src/AURA.Core/Memory/KnowledgeGraph.cs)
**Lightweight in-process knowledge graph stored in SQLite:**

```
Example:
  [User] --works_on--> [AURA Project]
  [AURA Project] --uses--> [Semantic Kernel]
  [Semantic Kernel] --version--> [1.77]
  [User] --prefers--> [Dark Mode]
  [User] --last_opened--> [Report.docx]
```

- **Entity extraction**: When user mentions people, projects, files, topics → auto-extract and store
- **Relationship tracking**: "I'm working on AURA using C#" → creates edges
- **Graph queries**: "What am I working on?" → traverses graph from [User] node
- **Complements RAG**: Graph provides structured relationships; vector store provides semantic similarity

#### [NEW] [AppIndexer.cs](file:///d:/DEV/C%23/AI/Assist/AURA/src/AURA.Core/Memory/AppIndexer.cs)
- Scans: Start Menu, Desktop, Program Files, user-specified paths
- Extracts: name, exe path, icon, category (via registry/shortcut metadata)
- Background refresh every 30 minutes
- Fuzzy search (Levenshtein distance) for natural-language app launching
- Tracks launch frequency for "most used" ranking

---

### Phase 4 — Agent Loop & Orchestration

#### [NEW] [AuraAgent.cs](file:///d:/DEV/C%23/AI/Assist/AURA/src/AURA.Core/Agent/AuraAgent.cs)

**Complete agent loop:**
```
User Input
    │
    ▼
┌─ Context Assembly ─────────────────────────┐
│  1. Load conversation history (last N msgs) │
│  2. RAG: embed query → search vectors       │
│  3. Graph: query relevant entities/edges    │
│  4. Build system prompt + context injection │
└────────────────────────────────────────────┘
    │
    ▼
┌─ LLM Routing ─────────────────────────────┐
│  LlmRouter decides: local or cloud?        │
│  Send prompt + tools to selected provider  │
└────────────────────────────────────────────┘
    │
    ▼
┌─ Tool Loop (Auto Function Calling) ────────┐
│  LLM requests tool? → SK executes plugin   │
│  Feed result back → LLM reasons again      │
│  Repeat until final text response           │
│  Max depth: 10 iterations                   │
└────────────────────────────────────────────┘
    │
    ▼
┌─ Post-Processing ─────────────────────────┐
│  1. Save messages to ConversationStore     │
│  2. Extract entities → KnowledgeGraph      │
│  3. Embed important content → VectorStore  │
│  4. Log tool executions → audit table      │
│  5. Stream response tokens → UI            │
└────────────────────────────────────────────┘
```

#### [NEW] [AgentConfig.cs](file:///d:/DEV/C%23/AI/Assist/AURA/src/AURA.Core/Agent/AgentConfig.cs)
System prompt:
```
You are AURA (Automated User Response Agent), an intelligent desktop 
assistant. You have access to tools that let you: read/write files, 
search the web, control Windows settings, run commands, generate and 
execute Python scripts, and more. 

When a task requires capabilities beyond your built-in tools, generate 
a Python script, execute it, and return the results. Save useful scripts 
for future reuse.

Always prefer local actions over asking the user to do things manually.
```

---

### Phase 5 — Plugins (Full Roster)

#### Core Plugins

##### [NEW] [FileSystemPlugin.cs](file:///d:/DEV/C%23/AI/Assist/AURA/src/AURA.Plugins/Core/FileSystemPlugin.cs)
| `[KernelFunction]` | Description |
|:---|:---|
| `ReadFile(path)` | Read text from any file |
| `WriteFile(path, content)` | Write/create text file |
| `AppendToFile(path, content)` | Append text to existing file |
| `SearchFiles(directory, pattern, recursive)` | Glob/regex search |
| `ListDirectory(path)` | List contents with metadata |
| `GetFileInfo(path)` | Size, dates, attributes |
| `CopyFile(source, dest)` | Copy file |
| `MoveFile(source, dest)` | Move/rename |
| `DeleteFile(path)` | Delete (with confirmation) |

##### [NEW] [ProcessPlugin.cs](file:///d:/DEV/C%23/AI/Assist/AURA/src/AURA.Plugins/Core/ProcessPlugin.cs)
| Function | Description |
|:---|:---|
| `LaunchApp(name)` | Fuzzy search AppIndex → launch |
| `RunPowerShell(command)` | Execute PowerShell command, return output |
| `RunCmd(command)` | Execute CMD command |
| `ListRunningProcesses()` | Active processes (name, PID, memory) |
| `KillProcess(nameOrPid)` | Terminate process |
| `GetActiveWindowInfo()` | Foreground window title + process |

##### [NEW] [SystemInfoPlugin.cs](file:///d:/DEV/C%23/AI/Assist/AURA/src/AURA.Plugins/Core/SystemInfoPlugin.cs)
| Function | Description |
|:---|:---|
| `GetSystemInfo()` | OS, CPU, RAM, disk usage, uptime |
| `GetCurrentTime()` | Date/time/timezone |
| `GetNetworkStatus()` | Connection, IP, speed |
| `GetBatteryStatus()` | Level, charging state, time remaining |

##### [NEW] [ClipboardPlugin.cs](file:///d:/DEV/C%23/AI/Assist/AURA/src/AURA.Plugins/Core/ClipboardPlugin.cs)
| Function | Description |
|:---|:---|
| `GetClipboardText()` | Read clipboard |
| `SetClipboardText(text)` | Write to clipboard |

##### [NEW] [WebSearchPlugin.cs](file:///d:/DEV/C%23/AI/Assist/AURA/src/AURA.Plugins/Core/WebSearchPlugin.cs)
| Function | Description |
|:---|:---|
| `SearchWeb(query)` | ★ Bing/Google search → return top results with snippets |
| `FetchWebPage(url)` | ★ Download + extract text from a URL |
| `OpenUrlInBrowser(url)` | Open in default browser |

**Web search enables answering ANY query** — if the LLM doesn't know, it searches the web, reads results, and synthesizes an answer.

---

#### Advanced Plugins

##### [NEW] [WindowsSettingsPlugin.cs](file:///d:/DEV/C%23/AI/Assist/AURA/src/AURA.Plugins/Advanced/WindowsSettingsPlugin.cs)
| Function | Description | API Used |
|:---|:---|:---|
| `SetVolume(level)` | Set system volume 0-100 | AudioSwitcher |
| `MuteUnmute()` | Toggle mute | AudioSwitcher |
| `SetBrightness(level)` | Set display brightness | BrightnessOverride |
| `ToggleDarkMode()` | Switch light/dark theme | Registry (PersonalizeKey) |
| `OpenSettingsPage(page)` | Open any settings page | `ms-settings:` URI |
| `GetDisplayInfo()` | Resolution, refresh rate | Win32 API |
| `SetWallpaper(path)` | Change desktop wallpaper | SystemParametersInfo |

##### [NEW] [PythonPlugin.cs](file:///d:/DEV/C%23/AI/Assist/AURA/src/AURA.Plugins/Advanced/PythonPlugin.cs)
**★ The "anything is possible" plugin.** When no built-in tool can handle a task, the LLM generates a Python script, executes it, and returns results.

| Function | Description |
|:---|:---|
| `GenerateAndRunPython(taskDescription)` | LLM writes Python → execute → return output |
| `RunExistingScript(scriptName)` | Run a previously cached script |
| `ListCachedScripts()` | Show all saved scripts with descriptions |
| `InstallPythonPackage(package)` | `pip install` for required dependencies |

**Script lifecycle:**
```
1. LLM determines built-in tools can't handle the task
2. LLM generates Python script via PythonPlugin.GenerateAndRunPython()
3. Script is saved to ./scripts/{timestamp}_{name}.py
4. Executed via System.Diagnostics.Process with -u flag (unbuffered)
5. stdout/stderr captured and returned to LLM
6. Script metadata (name, description, tags) saved to ScriptCache table
7. Next time similar task comes → LLM calls RunExistingScript() to reuse
```

**Safety:** Scripts run in a sandboxed working directory. Destructive commands require user confirmation via UI prompt.

##### [NEW] [FileAnalyzerPlugin.cs](file:///d:/DEV/C%23/AI/Assist/AURA/src/AURA.Plugins/Advanced/FileAnalyzerPlugin.cs)
| Function | Description |
|:---|:---|
| `AnalyzeFile(path)` | Read + detect type + summarize content |
| `ExtractTextFromFile(path)` | Extract text from PDF, DOCX, CSV, JSON, XML |
| `CompareFiles(path1, path2)` | Diff two files |
| `ConvertFile(path, targetFormat)` | Format conversion (delegates to Python if needed) |

For binary formats (PDF, DOCX), auto-generates a Python script using `python-docx`, `PyPDF2`, etc.

##### [NEW] [CodeGeneratorPlugin.cs](file:///d:/DEV/C%23/AI/Assist/AURA/src/AURA.Plugins/Advanced/CodeGeneratorPlugin.cs)
| Function | Description |
|:---|:---|
| `CreateFile(path, content, language)` | Create any code/text file |
| `CreateProject(name, type, language)` | Scaffold a project (delegates to templates/CLI) |
| `GenerateCode(description, language)` | Generate code snippet → return to user |

##### [NEW] [RegistryPlugin.cs](file:///d:/DEV/C%23/AI/Assist/AURA/src/AURA.Plugins/Advanced/RegistryPlugin.cs)
| Function | Description |
|:---|:---|
| `ReadRegistryValue(hive, path, name)` | Read from HKCU/HKLM |
| `WriteRegistryValue(hive, path, name, value)` | Write to HKCU (with confirmation) |

> [!WARNING]
> Registry writes are restricted to `HKEY_CURRENT_USER` by default. `HKLM` requires elevation + explicit user approval.

---

### Phase 6 — Python Runtime & Script Cache

#### [NEW] [PythonRuntime.cs](file:///d:/DEV/C%23/AI/Assist/AURA/src/AURA.Core/Services/PythonRuntime.cs)
The engine that makes "if AURA can't do it natively, it writes Python":

```csharp
public class PythonRuntime
{
    // Execute a script file, capture stdout/stderr
    Task<ScriptResult> ExecuteScriptAsync(string scriptPath, string[] args, CancellationToken ct);
    
    // Execute inline Python code
    Task<ScriptResult> ExecuteCodeAsync(string pythonCode, CancellationToken ct);
    
    // Install a pip package
    Task<bool> InstallPackageAsync(string packageName);
    
    // Check if Python is available
    Task<PythonInfo> DetectPythonAsync();
}
```

**Features:**
- Auto-detects Python installation (tries `python`, `python3`, `py`)
- Runs with `-u` flag for unbuffered real-time output
- Timeout protection (default 60s, configurable)
- Captures both stdout and stderr
- Working directory isolated to `./scripts/`
- Streams output back to UI in real-time

#### [NEW] [ScriptCacheService.cs](file:///d:/DEV/C%23/AI/Assist/AURA/src/AURA.Core/Services/ScriptCacheService.cs)
- Saves every generated script with metadata (name, description, tags, language)
- Searchable by description or tags
- LLM can query: "Do I have a script that does X?" → search cache → reuse
- Tracks use_count and last_used for cleanup suggestions

---

### Phase 7 — The Particle Avatar (WebView2 + Three.js)

The avatar is the visual soul of AURA — a formation of **~800 luminescent particle dots** held together by digital force, morphing between 4 distinct states. Rendered via Three.js inside a WebView2 control embedded in a borderless transparent WPF window.

![AURA Avatar States — Spear, Wave, Core, Pulse](C:\Users\sreek\.gemini\antigravity-ide\brain\63d48f6c-b43d-4853-a84b-46e44f093399\avatar_states_concept_1781883836279.png)

---

#### Rendering Architecture

```mermaid
graph LR
    subgraph "WPF Layer"
        AW["AvatarWindow.xaml\nBorderless + Transparent\nAlways-On-Top"]
        AB["AvatarBridge.cs\nC# ↔ JS Interop"]
    end

    subgraph "WebView2 Layer"
        WV["WebView2 Control\nCompositionControl"]
    end

    subgraph "Three.js Layer"
        SC["Scene + Camera"]
        PS["ParticleSystem\n~800 Points\nBufferGeometry"]
        SH["Custom Shaders\nVertex: morphing\nFragment: glow"]
        FX["Post-Processing\nUnrealBloomPass\nHolographic Rings"]
        FM["Formation Manager\nSpear · Wave · Core · Pulse"]
    end

    AW --> WV
    AB -->|ExecuteScriptAsync| WV
    WV --> SC --> PS --> SH
    SC --> FX
    FM -->|target positions| PS
```

---

#### The 4 Avatar States

##### 🔷 State 1: IDLE — "The Spear"
> *Waiting for a command. AURA is online and ready.*

| Property | Value |
|:---|:---|
| **Formation** | ~800 dots aligned into a sleek vertical spear/diamond shape |
| **Color** | Cool cyan / neon blue (`#00E5FF` → `#0088FF`) |
| **Animation** | Slow breathing pulse — scale oscillates 1.0 ↔ 1.03 over 3s |
| **Glow** | Subtle bloom, particles pulse in luminosity |
| **Rings** | 2-3 holographic rings orbit slowly around the center axis |
| **Base** | Concentric circular grid pattern at the bottom (like the reference image) |
| **Ambient** | Faint particle dust floats around the spear |

**Particle distribution:** Points sampled along a parametric spear shape:
```javascript
// Spear formation — elongated diamond with sharp tips
for (let i = 0; i < PARTICLE_COUNT; i++) {
    const t = (i / PARTICLE_COUNT) * 2 - 1;  // -1 to 1 (bottom to top)
    const radius = (1 - Math.abs(t)) * MAX_RADIUS; // tapers at tips
    const angle = Math.random() * Math.PI * 2;
    positions[i] = new THREE.Vector3(
        Math.cos(angle) * radius * (0.5 + Math.random() * 0.5),
        t * SPEAR_HEIGHT,
        Math.sin(angle) * radius * (0.5 + Math.random() * 0.5)
    );
}
```

---

##### 🌊 State 2: LISTENING — "The Wave"
> *User activated AURA. Sharp ends dissolve, dots spread into a waveform.*

| Property | Value |
|:---|:---|
| **Formation** | Dots spread horizontally into a floating audio equalizer |
| **Color** | Brighter cyan with white peaks (`#00FFFF` → `#FFFFFF`) |
| **Animation** | Real-time ripple — bars spike up/down reacting to input |
| **Transition** | Spear → Wave: 0.8s ease-out morph |
| **Glow** | Increased bloom intensity |
| **Rings** | Expand outward and fade |

**Particle distribution:** Frequency-band bars spread across X axis:
```javascript
// Wave/equalizer formation
const BANDS = 32;
const BAR_WIDTH = TOTAL_WIDTH / BANDS;
for (let i = 0; i < PARTICLE_COUNT; i++) {
    const band = Math.floor((i / PARTICLE_COUNT) * BANDS);
    const barHeight = audioLevel[band] || Math.random(); // reactive
    positions[i] = new THREE.Vector3(
        (band - BANDS/2) * BAR_WIDTH + (Math.random() - 0.5) * BAR_WIDTH * 0.8,
        (Math.random() - 0.5) * barHeight * MAX_BAR_HEIGHT,
        (Math.random() - 0.5) * 0.3
    );
}
```

---

##### 🟣 State 3: THINKING — "The Core"
> *Agent is reasoning about a complex task. Dense spinning sphere.*

| Property | Value |
|:---|:---|
| **Formation** | Particles collapse into a dense, rapidly spinning spherical orb |
| **Color** | Deep purple → bright amber shift (`#8B00FF` ↔ `#FFB300`) |
| **Animation** | Sphere rotates on Y axis (2 rev/s), particles orbit internally |
| **Transition** | Any → Core: 0.5s rapid collapse (ease-in) |
| **Glow** | Intense bloom, pulsing brighter with each "thought cycle" |
| **Rings** | Tight energy rings orbit the sphere at different angles |
| **Extra** | Occasional spark particles ejected outward |

**Particle distribution:** Fibonacci sphere for even distribution:
```javascript
// Thinking sphere — fibonacci distribution for uniformity
const goldenAngle = Math.PI * (3 - Math.sqrt(5));
for (let i = 0; i < PARTICLE_COUNT; i++) {
    const y = 1 - (i / (PARTICLE_COUNT - 1)) * 2;
    const radiusAtY = Math.sqrt(1 - y * y);
    const theta = goldenAngle * i;
    positions[i] = new THREE.Vector3(
        Math.cos(theta) * radiusAtY * SPHERE_RADIUS,
        y * SPHERE_RADIUS,
        Math.sin(theta) * radiusAtY * SPHERE_RADIUS
    );
}
```

---

##### ⚡ State 4: SPEAKING — "The Pulse"
> *AI delivers output. Spear reforms with energy pulses traveling tip-to-base.*

| Property | Value |
|:---|:---|
| **Formation** | Returns to spear shape (same as Idle) |
| **Color** | Bright cyan core with white pulse rings |
| **Animation** | Rings of light travel from base → tip, synced with token output |
| **Transition** | Core → Pulse: 0.6s snap-back expansion |
| **Glow** | Each pulse ring creates a bloom burst |
| **Rings** | Multiple fast-traveling ring planes sweep upward along Y axis |
| **Sync** | Each streamed token triggers a pulse ring |

**Pulse ring effect:**
```javascript
// Traveling pulse ring — synced with token streaming
class PulseRing {
    constructor(y, speed, intensity) {
        this.geometry = new THREE.RingGeometry(0.3, 0.35, 64);
        this.material = new THREE.MeshBasicMaterial({
            color: 0x00FFFF, transparent: true, opacity: intensity
        });
        this.mesh = new THREE.Mesh(this.geometry, this.material);
        this.mesh.rotation.x = Math.PI / 2;
        this.mesh.position.y = y;
        this.speed = speed;
    }
    update(dt) {
        this.mesh.position.y += this.speed * dt;
        this.material.opacity *= 0.98; // fade as it travels
    }
}
```

---

#### GLSL Shaders

##### [NEW] [particle.vert](file:///d:/DEV/C%23/AI/Assist/AURA/src/AURA.UI/Avatar/shaders/particle.vert)
**Vertex shader** — handles GPU-side morphing between formations:
```glsl
attribute vec3 aTarget;       // target formation position
attribute float aRandom;      // per-particle random seed
uniform float uProgress;      // 0.0 = current, 1.0 = target
uniform float uTime;
uniform float uPointSize;

varying float vAlpha;
varying float vRandom;

void main() {
    // Smooth morph between current position and target
    vec3 morphed = mix(position, aTarget, uProgress);
    
    // Add organic float noise
    morphed.x += sin(uTime * 0.5 + aRandom * 6.28) * 0.02;
    morphed.y += cos(uTime * 0.7 + aRandom * 4.13) * 0.02;
    morphed.z += sin(uTime * 0.3 + aRandom * 5.17) * 0.02;
    
    vec4 mvPos = modelViewMatrix * vec4(morphed, 1.0);
    gl_PointSize = uPointSize * (300.0 / -mvPos.z);
    gl_Position = projectionMatrix * mvPos;
    
    vAlpha = 0.6 + 0.4 * sin(uTime * 2.0 + aRandom * 6.28);
    vRandom = aRandom;
}
```

##### [NEW] [particle.frag](file:///d:/DEV/C%23/AI/Assist/AURA/src/AURA.UI/Avatar/shaders/particle.frag)
**Fragment shader** — glowing dot with soft radial falloff:
```glsl
uniform vec3 uColor;
uniform vec3 uColorAlt;
uniform float uTime;

varying float vAlpha;
varying float vRandom;

void main() {
    // Circular point with soft edge
    float dist = length(gl_PointCoord - vec2(0.5));
    if (dist > 0.5) discard;
    
    // Soft glow falloff
    float strength = 1.0 - (dist * 2.0);
    strength = pow(strength, 2.0);
    
    // Color blend based on per-particle random
    vec3 color = mix(uColor, uColorAlt, vRandom);
    
    gl_FragColor = vec4(color * strength * 1.5, strength * vAlpha);
}
```

---

#### C# ↔ JavaScript Bridge

##### [NEW] [AvatarBridge.cs](file:///d:/DEV/C%23/AI/Assist/AURA/src/AURA.UI/Controls/AvatarBridge.cs)
Communication between the C# orchestration layer and the JS particle engine:

```csharp
public class AvatarBridge
{
    private readonly WebView2 _webView;
    
    // Change avatar state from C#
    public async Task SetStateAsync(AvatarState state)
    {
        await _webView.ExecuteScriptAsync(
            $"window.aura.setState('{state}')");
    }
    
    // Trigger a pulse ring (called per streamed token)
    public async Task PulseAsync()
    {
        await _webView.ExecuteScriptAsync(
            "window.aura.pulse()");
    }
    
    // Update audio levels for Wave state
    public async Task SetAudioLevelsAsync(float[] levels)
    {
        var json = JsonSerializer.Serialize(levels);
        await _webView.ExecuteScriptAsync(
            $"window.aura.setAudioLevels({json})");
    }
    
    // Set color theme
    public async Task SetColorAsync(string hex, string hexAlt)
    {
        await _webView.ExecuteScriptAsync(
            $"window.aura.setColors('{hex}', '{hexAlt}')");
    }
}

public enum AvatarState
{
    Idle,       // Spear
    Listening,  // Wave
    Thinking,   // Core
    Speaking,   // Pulse
    Executing,  // Core (amber) — tool/script running
    Error       // Red flash + shake
}
```

---

#### [NEW] [AvatarWindow.xaml](file:///d:/DEV/C%23/AI/Assist/AURA/src/AURA.UI/Views/AvatarWindow.xaml)
```xml
<Window WindowStyle="None" AllowsTransparency="True" 
        Background="Transparent" Topmost="True"
        Width="400" Height="600">
    <Grid>
        <wv2:WebView2 x:Name="AvatarView"
                      DefaultBackgroundColor="Transparent"
                      Source="avatar/index.html" />
    </Grid>
</Window>
```
- Borderless, transparent, always-on-top
- Draggable via mouse on the avatar area
- Snaps to screen edges
- Double-click → expands ChatOverlay

---

### Phase 8 — Chat Overlay & Settings UI

#### [NEW] [ChatOverlay.xaml](file:///d:/DEV/C%23/AI/Assist/AURA/src/AURA.UI/Views/ChatOverlay.xaml)
- Glassmorphism dark panel with acrylic blur
- Slides in from the avatar position with spring animation
- Streaming token display (updates per-token with avatar pulse sync)
- **Tool execution indicators** — animated badges showing which tools are running
- **Script output panel** — expandable dark terminal section for Python output
- Markdown rendering for code blocks
- **Provider badge** — shows "⚡ Local" or "☁️ Cloud: GPT-4o" etc.
- Message bubbles: user (right, dark glass) vs AURA (left, cyan-tinted)

#### [NEW] [SettingsWindow.xaml](file:///d:/DEV/C%23/AI/Assist/AURA/src/AURA.UI/Views/SettingsWindow.xaml)
- LLM provider configuration (endpoints, API keys, model names)
- Escalation policy (auto / always-local / always-cloud)
- Hotkey customization
- Avatar color theme picker
- Python path configuration
- Web search API key
- Data management (clear history, export conversations)

---

## Dynamic Plugin Architecture (Future-Proof)

For Phase 1, plugins are **compiled-in** for speed and reliability. But the architecture is designed for drop-in extensibility:

```csharp
// Every plugin implements IPluginMetadata
public interface IPluginMetadata
{
    string Name { get; }
    string Description { get; }
    string Version { get; }
    string[] RequiredCapabilities { get; } // e.g., ["network", "filesystem"]
}
```

**Phase 2 enhancement — Dynamic loading:**
```
./plugins/
  ├── SpotifyPlugin.dll        ← Drop in, restart, AURA can control Spotify
  ├── HomeAssistantPlugin.dll  ← Drop in, AURA controls your smart home
  └── EmailPlugin.dll          ← Drop in, AURA can read/send email
```

The agent discovers new plugins at startup, reads their `[KernelFunction]` attributes, and exposes them to the LLM automatically.

---

## User Review Required

> [!IMPORTANT]
> **Hotkey**: Defaulting to `Ctrl+Space`. Want a different combo?

> [!IMPORTANT]
> **Cloud API Keys**: The app will work 100% locally with just LM Studio (no API keys needed). Cloud fallback is **optional** — you can add API keys later via Settings. Is this approach OK?

> [!IMPORTANT]
> **Python dependency**: The `PythonPlugin` requires Python installed on your system. AURA will auto-detect it. If Python is not found, the plugin will be disabled (not break the app). Should I also support auto-installing Python via `winget`?

> [!WARNING]
> **Web Search costs**: Bing Search API requires an Azure subscription (free tier: 1000 calls/month). Google Custom Search also has a free tier (100/day). As a **free alternative**, I can implement scraping DuckDuckGo (no API key needed, but less reliable). Which do you prefer?

## Open Questions

1. **WPF confirmed?** Best for transparent overlays, system tray, animations. WinUI 3 can be added later as an alternative frontend.

2. **Which cloud providers do you have API keys for?** (OpenAI, Gemini, Claude, or none yet — all optional)

3. **Python version**: Which Python version do you have installed? (3.10+, 3.11, 3.12, 3.13?)

4. **Embedding model**: For vector memory, options:
   - LM Studio embedding model (e.g., `nomic-embed-text`) — simplest
   - ONNX local model (`bge-micro-v2`) — no server dependency
   - Cloud embeddings (OpenAI `text-embedding-3-small`) — best quality

---

## Verification Plan

### Automated Tests
```bash
dotnet build AURA.sln
dotnet test tests/AURA.Core.Tests/
dotnet test tests/AURA.Plugins.Tests/
```

### Manual Verification Scenarios
| # | Test | Expected |
|:---|:---|:---|
| 1 | "What time is it?" | `SystemInfoPlugin.GetCurrentTime()` auto-called → answer |
| 2 | "Open Notepad" | `ProcessPlugin.LaunchApp("Notepad")` → Notepad opens |
| 3 | "Find all .cs files in my project" | `FileSystemPlugin.SearchFiles()` → file list |
| 4 | "Set volume to 50%" | `WindowsSettingsPlugin.SetVolume(50)` → volume changes |
| 5 | "What's the weather in NYC?" | `WebSearchPlugin.SearchWeb()` → web results → answer |
| 6 | "Create a Python script that downloads an image from URL" | `PythonPlugin.GenerateAndRunPython()` → script created + saved |
| 7 | "Summarize this PDF: C:\docs\report.pdf" | `FileAnalyzerPlugin.AnalyzeFile()` → Python PDF parser → summary |
| 8 | "What did we talk about yesterday?" | RAG vector search → retrieve past conversation → answer |
| 9 | Close app → reopen → ask follow-up | ConversationStore loads history → context preserved |
| 10 | LM Studio offline → ask complex question | LlmRouter → escalates to cloud → answer |

### Performance Targets
| Metric | Target |
|:---|:---|
| Cold startup | < 3 seconds |
| Hotkey → overlay | < 200ms |
| Memory (idle) | < 80MB |
| Memory (active) | < 250MB |
| Simple query (local) | < 2s to first token |
| DB query | < 50ms |
| Python script execution | < 5s typical |
| App index search | < 100ms |
