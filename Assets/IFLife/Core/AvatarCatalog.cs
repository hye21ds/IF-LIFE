namespace IFLife
{
    public static class AvatarCatalog
    {
        static readonly string[] Ids = { "F01", "M01", "F02", "M02" };
        public const int Count = 4;

        public static bool IsValid(int avatar) { return avatar >= 0 && avatar < Count; }

        public static string Id(int avatar) { return Ids[IsValid(avatar) ? avatar : 0]; }
    }
}
