namespace Game.Application
{
    /// <summary>아이디 규칙: 영문 소문자·숫자 4~16자.</summary>
    public static class AccountId
    {
        public const int MinLength = 4;
        public const int MaxLength = 16;

        public static bool IsValid(string id)
        {
            if (id == null || id.Length < MinLength || id.Length > MaxLength) return false;

            foreach (var c in id)
            {
                var allowed = (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9');
                if (!allowed) return false;
            }

            return true;
        }
    }
}
