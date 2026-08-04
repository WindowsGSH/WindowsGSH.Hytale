using System.Text.Json;
using System.Text.Json.Nodes;
using WindowsGSH.Core.Modules;
using WindowsGSH.Core.Servers;

namespace WindowsGSH.Modules.Hytale;

internal static class HytaleSettings
{
    public static async Task<IReadOnlyDictionary<string, object?>> ReadAsync(string installPath, CancellationToken cancellationToken)
    {
        var root = await LoadAsync(Path.Combine(installPath, "config.json"), cancellationToken);
        var values = new Dictionary<string, object?>();
        CopyString(root, "ServerName", values, "server.name"); CopyString(root, "MOTD", values, "server.motd"); CopyString(root, "Password", values, "server.password");
        CopyInt(root, "MaxPlayers", values, "server.maxPlayers"); CopyInt(root, "MaxViewRadius", values, "server.maxViewRadius");
        if (root["Defaults"] is JsonObject defaults) { CopyString(defaults, "GameMode", values, "server.gameMode"); CopyString(defaults, "World", values, "server.defaultWorld"); }
        CopyBool(root, "DefaultModsEnabled", values, "mods.defaultEnabled");
        return values;
    }

    public static async Task WriteAsync(ServerInstance instance, CancellationToken cancellationToken)
    {
        var path=Path.Combine(instance.InstallPath,"config.json"); var root=await LoadAsync(path,cancellationToken);
        root["ServerName"]=Get(instance,"server.name","Hytale Server"); root["MOTD"]=Get(instance,"server.motd",""); root["Password"]=Get(instance,"server.password","");
        root["MaxPlayers"]=Int(instance,"server.maxPlayers",100,1,999); root["MaxViewRadius"]=Int(instance,"server.maxViewRadius",16,4,32);
        var defaults=root["Defaults"] as JsonObject??new JsonObject(); defaults["GameMode"]=Mode(Get(instance,"server.gameMode","Adventure")); defaults["World"]=World(Get(instance,"server.defaultWorld","default")); root["Defaults"]=defaults;
        root["DefaultModsEnabled"]=Bool(instance,"mods.defaultEnabled",true);
        await File.WriteAllTextAsync(path,root.ToJsonString(new JsonSerializerOptions{WriteIndented=true})+Environment.NewLine,cancellationToken);
    }

    private static async Task<JsonObject> LoadAsync(string path,CancellationToken cancellationToken){if(!File.Exists(path))return new JsonObject();await using var stream=File.OpenRead(path);return await JsonNode.ParseAsync(stream,cancellationToken:cancellationToken) as JsonObject??new JsonObject();}
    private static void CopyString(JsonObject source,string key,IDictionary<string,object?> target,string targetKey){if(source[key] is JsonValue value&&value.TryGetValue<string>(out var parsed))target[targetKey]=parsed;}
    private static void CopyInt(JsonObject source,string key,IDictionary<string,object?> target,string targetKey){if(source[key] is JsonValue value&&value.TryGetValue<int>(out var parsed))target[targetKey]=parsed;}
    private static void CopyBool(JsonObject source,string key,IDictionary<string,object?> target,string targetKey){if(source[key] is JsonValue value&&value.TryGetValue<bool>(out var parsed))target[targetKey]=parsed;}
    private static string Get(ServerInstance instance,string key,string fallback)=>instance.Settings.TryGetValue(key,out var value)&&value is not null?value.ToString()!.Trim():fallback;
    private static int Int(ServerInstance instance,string key,int fallback,int min,int max)=>int.TryParse(Get(instance,key,fallback.ToString()),out var value)&&value>=min&&value<=max?value:fallback;
    private static bool Bool(ServerInstance instance,string key,bool fallback)=>bool.TryParse(Get(instance,key,fallback.ToString()),out var value)?value:fallback;
    private static string Mode(string value)=>value.Equals("Creative",StringComparison.OrdinalIgnoreCase)?"Creative":"Adventure";
    private static string World(string value){if(string.IsNullOrWhiteSpace(value)||value.Length>64||value.IndexOfAny(Path.GetInvalidFileNameChars())>=0||value is "." or "..")throw new InvalidDataException("Default World is invalid.");return value;}
}
