using SakuraDiscover;

static partial class Tests
{
    static void PlayerFormatting()
    {
        Check(Fmt.Players(999) == "999" && Fmt.Players(1000) == "1k" && Fmt.Players(1234) == "1.2k", "small: " + Fmt.Players(1234));
        Check(Fmt.Players(56789) == "56.8k" && Fmt.Players(1200000) == "1.2M" && Fmt.Players(0) == "0", "big: " + Fmt.Players(56789) + " " + Fmt.Players(1200000));
    }
}
