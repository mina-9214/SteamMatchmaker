namespace SteamMatchMaker.Models
{
    public class SteamOwnedGamesResponse
    {
        public SteamOwnedGamesResponseData Response { get; set; }
    }

    public class SteamOwnedGamesResponseData
    {
        public int Game_Count { get; set; }
        public List<SteamGameDetails> Games { get; set; }
    }

    public class SteamGameDetails
    {
        public int Appid { get; set; }
        public string Name { get; set; }
        public int Playtime_Forever { get; set; }
        public string Img_Icon_Url { get; set; }
    }
}