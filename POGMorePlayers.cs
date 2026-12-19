using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Json;
using Il2Cpp;
using Il2CppGame.Networking;
using MelonLoader;
using MelonLoader.Utils;
using POGMods.Config;

namespace POGMorePlayers;

public sealed class POGMorePlayers : MelonMod
{
    private const int DefaultMaxPlayers = 10;
    private const int MinPlayers = 2;
    private const int MaxPlayers = 32;
    private const string ModConfigDirectory = "POGMorePlayers";
    private const string ConfigFileName = "config.json";

    private static readonly string ConfigDirectory = Path.Combine(MelonEnvironment.UserDataDirectory, "ModManager", ModConfigDirectory);
    private static readonly string ConfigPath = Path.Combine(ConfigDirectory, ConfigFileName);
    private static readonly JsonSerializerOptions ConfigSerializerOptions = new() { WriteIndented = true, PropertyNameCaseInsensitive = true };

    private static int _maxPlayers = DefaultMaxPlayers;

    public override void OnInitializeMelon()
    {
        EnsureConfigDirectory();
        LoadConfig();
        RegisterPogConfig();
        PatchHostServer();
        ApplyCurrentServerLimit();

        MelonLogger.Msg($"POGMorePlayers has been loaded. Max players set to {_maxPlayers}.");
    }

    private static void EnsureConfigDirectory()
    {
        Directory.CreateDirectory(ConfigDirectory);
    }

    private static void LoadConfig()
    {
        try
        {
            if (!File.Exists(ConfigPath))
            {
                SaveConfig();
                return;
            }

            var config = JsonSerializer.Deserialize<ConfigData>(File.ReadAllText(ConfigPath), ConfigSerializerOptions);
            if (config != null)
            {
                _maxPlayers = Math.Clamp(config.MaxPlayers, MinPlayers, MaxPlayers);
                return;
            }
        }
        catch (Exception ex)
        {
            MelonLogger.Warning($"Failed to load config from {ConfigPath}: {ex.Message}");
        }

        _maxPlayers = DefaultMaxPlayers;
        SaveConfig();
    }

    private static void SaveConfig()
    {
        try
        {
            EnsureConfigDirectory();
            var config = new ConfigData { MaxPlayers = _maxPlayers };
            var json = JsonSerializer.Serialize(config, ConfigSerializerOptions);
            File.WriteAllText(ConfigPath, json);
        }
        catch (Exception ex)
        {
            MelonLogger.Warning($"Failed to save config to {ConfigPath}: {ex.Message}");
        }
    }

    private static void RegisterPogConfig()
    {
        try
        {
            POGConfig.Register(
                "POGMorePlayers",
                new List<ConfigEntry>
                {
                    new SliderEntry(
                        "Max Players",
                        () => _maxPlayers,
                        value =>
                        {
                            _maxPlayers = Math.Clamp((int)Math.Round(value), MinPlayers, MaxPlayers);
                            SaveConfig();
                            ApplyCurrentServerLimit();
                        },
                        MinPlayers,
                        MaxPlayers,
                        value => $"{Math.Round(value, MidpointRounding.AwayFromZero):F0}",
                        null,
                        0f,
                        true,
                        true)
                        // .Info("Sets the host connection cap and the maximum members advertised by new EOS lobbies. Recreate an existing lobby after changing this value.")
                },
                new ModInfo("1.0.0", "Max server player count control", "GlitchApotamus"));

            MelonLogger.Msg("POG Config entry registered for max player count.");
        }
        catch (Exception ex)
        {
            MelonLogger.Warning($"Could not register POG Config option: {ex.Message}");
        }
    }

    private static void PatchHostServer()
    {
        var harmony = new HarmonyLib.Harmony("POGMorePlayers");
        var serverPrefix = new HarmonyLib.HarmonyMethod(
            typeof(POGMorePlayers).GetMethod(nameof(ApplyServerLimitPrefix), BindingFlags.NonPublic | BindingFlags.Static));
        var lobbyPrefix = new HarmonyLib.HarmonyMethod(
            typeof(POGMorePlayers).GetMethod(nameof(ApplyLobbyLimitPrefix), BindingFlags.NonPublic | BindingFlags.Static));

        harmony.Patch(typeof(NetworkHandler).GetMethod(nameof(NetworkHandler.HostServer))!, prefix: serverPrefix);
        harmony.Patch(typeof(NetworkHandler).GetMethod(nameof(NetworkHandler.HostServerDebug))!, prefix: serverPrefix);
        harmony.Patch(typeof(ServicesEOS).GetMethod(nameof(ServicesEOS.CreateLobbyInternal))!, prefix: lobbyPrefix);
        MelonLogger.Msg("Patched Netcode hosting and EOS lobby creation.");
    }

    private static void ApplyServerLimitPrefix(NetworkHandler __instance)
    {
        ApplyServerLimit(__instance);
    }

    private static void ApplyLobbyLimitPrefix(ServicesEOS __instance)
    {
        ApplyServiceLimit(__instance);
    }

    private static void ApplyCurrentServerLimit()
    {
        var handler = NetworkHandler.Singleton;
        if (handler != null)
        {
            ApplyServerLimit(handler);
        }
    }

    private static void ApplyServerLimit(NetworkHandler handler)
    {
        handler.m_maxClientCount = _maxPlayers;
        ApplyServiceLimit(handler.OnlineService);
        MelonLogger.Msg($"Applied max player cap of {_maxPlayers} to the network host and EOS lobby service.");
    }

    private static void ApplyServiceLimit(ServicesEOS service)
    {
        if (service != null)
        {
            service.m_maxPlayerCount = (uint)_maxPlayers;
        }
    }

    private sealed class ConfigData
    {
        public int MaxPlayers { get; set; } = DefaultMaxPlayers;
    }
}
