using RaccoonRush.Core;
namespace RaccoonRush.Game
{
    /// <summary>Stands in for Unity/Assets/Game/RelayLink.cs here, because that needs Unity's network packages. The Screenshots job compiles the real one.</summary>
    public sealed class RelayLink : ILink
    {
        public string Code => ""; public string Error => null; public bool Ready => false; public bool Hosting => false;
        public static RelayLink Host() => new RelayLink(); public static RelayLink Join(string code) => new RelayLink(); public void Step() { } public void Flush() { } public static string Player;
        public static RelayLink Direct(bool host, ushort port) => new RelayLink();
        public void Send(int peer, byte[] data, int length, bool reliable) { } public bool Receive(out int peer, out LinkEvent what, out byte[] data) { peer = 0; what = default; data = null; return false; } public void Drop(int peer) { } public void Close() { }
    }
}
