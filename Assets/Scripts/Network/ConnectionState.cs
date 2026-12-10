// Split from ConnectionManager.cs (one type per file).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Fener.Core;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fener.Network
{
    public enum ConnectionState { Offline, Connecting, Host, Client, Solo, Disconnecting }
}
