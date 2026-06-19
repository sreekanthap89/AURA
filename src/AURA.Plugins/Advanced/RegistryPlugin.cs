using System.ComponentModel;
using Microsoft.SemanticKernel;
using Microsoft.Win32;

namespace AURA.Plugins.Advanced;

/// <summary>
/// Registry operations — safe read/write to the Windows Registry.
/// Defaults to HKCU for safety.
/// </summary>
public sealed class RegistryPlugin
{
    [KernelFunction, Description("Read a value from the Windows Registry (HKCU by default)")]
    public string ReadRegistryValue(
        [Description("Registry path (e.g., 'Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize')")] string path,
        [Description("Name of the value to read")] string name,
        [Description("Hive to read from (HKCU or HKLM)")] string hive = "HKCU")
    {
        try
        {
            using var key = GetBaseKey(hive).OpenSubKey(path, writable: false);
            if (key is null)
                return $"Error: Key not found: {hive}\\{path}";

            var value = key.GetValue(name);
            if (value is null)
                return $"Error: Value '{name}' not found in {hive}\\{path}";

            return $"Registry value: {value} (Type: {key.GetValueKind(name)})";
        }
        catch (Exception ex)
        {
            return $"Error reading registry: {ex.Message}";
        }
    }

    [KernelFunction, Description("Write a value to the Windows Registry (Restricted to HKCU for safety)")]
    public string WriteRegistryValue(
        [Description("Registry path (e.g., 'Software\\MyApp\\Settings')")] string path,
        [Description("Name of the value to write")] string name,
        [Description("Value to write")] string value,
        [Description("Data type (String, DWord, QWord)")] string type = "String")
    {
        try
        {
            // Only allow HKCU for automatic writes to prevent system corruption
            using var key = Registry.CurrentUser.CreateSubKey(path, writable: true);
            
            var valueKind = type.ToLowerInvariant() switch
            {
                "dword" => RegistryValueKind.DWord,
                "qword" => RegistryValueKind.QWord,
                "expandstring" => RegistryValueKind.ExpandString,
                "multistring" => RegistryValueKind.MultiString,
                _ => RegistryValueKind.String
            };

            if (valueKind == RegistryValueKind.DWord && int.TryParse(value, out var iVal))
                key.SetValue(name, iVal, valueKind);
            else if (valueKind == RegistryValueKind.QWord && long.TryParse(value, out var lVal))
                key.SetValue(name, lVal, valueKind);
            else
                key.SetValue(name, value, valueKind);

            return $"Successfully wrote to HKCU\\{path} : {name} = {value}";
        }
        catch (Exception ex)
        {
            return $"Error writing to registry: {ex.Message}";
        }
    }

    private static RegistryKey GetBaseKey(string hive)
    {
        return hive.ToUpperInvariant() switch
        {
            "HKLM" or "HKEY_LOCAL_MACHINE" => Registry.LocalMachine,
            "HKCR" or "HKEY_CLASSES_ROOT" => Registry.ClassesRoot,
            "HKU" or "HKEY_USERS" => Registry.Users,
            _ => Registry.CurrentUser
        };
    }
}
