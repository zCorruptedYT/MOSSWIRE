using UnityEngine;
using BepInEx;
using Mosswire.Core;
using Mosswire.Stuff;
using Mosswire.Libraries;

namespace Mosswire.Plugin;

[BepInPlugin(Constantss.GUID, Constantss.Name, Constantss.Version)]
public class Plugin : BaseUnityPlugin
{
    void Start()
    {
        PatchLoader.Apply();
    }

    void Awake()
    {
        GameObject Plugin = new GameObject(Constantss.ObjectName);
        Plugin.AddComponent<Main>();
        Plugin.AddComponent<RoomStatusPanel>();
        DontDestroyOnLoad(Plugin);
    }
}