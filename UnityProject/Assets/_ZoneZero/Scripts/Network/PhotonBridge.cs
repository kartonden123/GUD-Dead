// #if PHOTON_PUN2
// /// <summary>
// /// Zone Zero BR - Photon PUN2 bridge (optional multiplayer mode, up to 50 players).
// ///
// /// HOW TO ENABLE
// /// 1. Import "PUN 2 - FREE" from the Unity Asset Store into this project.
// /// 2. Create a free Photon account (photonengine.com), make an app (Fusion/PUN)
// ///    and paste your App Id into Assets/Photon/PhotonUnityNetworking/Resources/PhotonServerSettings.
// /// 3. Player Settings > Scripting Define Symbols: add  PHOTON_PUN2
// /// 4. Delete the "#if PHOTON_PUN2" / "#endif" wrapper lines in this file so it compiles.
// /// 5. In MatchController.StartMatch(), replace the offline bot spawn with:
// ///        PhotonConnector.ConnectAndJoin(GameConfig.MaxNetworkPlayers);
// ///
// /// WHAT IT SYNCS (all authoritative clients, master host = room owner):
// ///   - player transform (PhotonTransformView) + animations
// ///   - shooting RPCs (hitscan) and damage RPCs
// ///   - zone phase timer (master client only) via room properties
// ///   - loot spawn table (deterministic seed shared in room properties)
// /// </summary>

// using Photon.Pun;
// using Photon.Realtime;
// using UnityEngine;

// namespace ZoneZero
// {
//     public class PhotonConnector : MonoBehaviourPunCallbacks
//     {
//         public static PhotonConnector Instance { get; private set; }

//         public void Awake()
//         {
//             if (Instance != null) { Destroy(gameObject); return; }
//             Instance = this;
//             DontDestroyOnLoad(gameObject);
//         }

//         public static void ConnectAndJoin(int maxPlayers)
//         {
//             if (!PhotonNetwork.IsConnected)
//                 PhotonNetwork.ConnectUsingSettings();
//             PhotonNetwork.AutomaticallySyncScene = true;
//             PhotonNetwork.GameVersion = "1.0";
//             var room = new RoomOptions { MaxPlayers = (byte)maxPlayers };
//             PhotonNetwork.JoinOrCreateRoom("zonezero-br", room, TypedLobby.Default);
//         }

//         public override void OnJoinedRoom()
//         {
//             // Spawn the local avatar. Master client owns the zone + loot seed.
//             var spawn = MatchController.Instance.RandomSpawnPoint();
//             var go = PhotonNetwork.Instantiate("Prefabs/Bot", spawn, Quaternion.identity);
//             if (go.GetComponent<PhotonView>().IsMine)
//                 go.AddComponent<PlayerController>(); // promoted to a full local rig
//         }

//         [PunRPC]
//         public void RpcApplyDamage(int viewId, float amount, Vector3 dir, int attackerId, bool headshot)
//         {
//             var view = PhotonView.Find(viewId);
//             if (view == null) return;
//             var vitals = view.GetComponent<CharacterVitals>();
//             if (vitals != null) vitals.TakeDamage(amount, view.transform.position, dir, attackerId, headshot);
//         }

//         [PunRPC]
//         public void RpcFireFx(Vector3 origin, Vector3 dir, string tracer)
//         {
//             Fx.Spawn(tracer, origin, Quaternion.LookRotation(dir), 0.08f);
//         }

//         public static void SyncDamage(IDamageable target, float amount, Vector3 dir, int attackerId, bool headshot)
//         {
//             var view = (target as MonoBehaviour)?.GetComponent<PhotonView>();
//             if (view != null)
//                 view.RPC(nameof(RpcApplyDamage), RpcTarget.All, view.ViewID, amount, dir, attackerId, headshot);
//         }
//     }
// }
// #endif
