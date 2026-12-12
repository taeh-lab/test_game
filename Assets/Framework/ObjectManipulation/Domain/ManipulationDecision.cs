namespace StarterKit.Features.ObjectManipulation
{
    public enum ManipulationAction { Press, BeginDrag, Drop }
    public readonly struct ManipulationDecision
    {
        public readonly bool Allowed;
        public readonly string Code;
        ManipulationDecision(bool allowed, string code) { Allowed = allowed; Code = code; }
        public static ManipulationDecision Allow() => new ManipulationDecision(true, "ok");
        public static ManipulationDecision Deny(string code) => new ManipulationDecision(false, string.IsNullOrWhiteSpace(code) ? "denied" : code);
    }
}
