using System.Text.Json;
using SteamMatchMaker.Models;

namespace SteamMatchMaker.Services
{
    public class SteamApiService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _config;

        // 建構子注入：跟系統要 HttpClient 和設定檔
        public SteamApiService(HttpClient httpClient, IConfiguration config)
        {
            _httpClient = httpClient;
            _config = config;
        }

        public async Task<List<SteamGameDetails>> GetOwnedGamesAsync(string steamId)
        {
            var apiKey = _config["Steam:ApplicationKey"]; // 從保險箱拿出鑰匙

            // include_appinfo=true 這個參數超重要！沒加的話 Steam 只會給你冷冰冰的 ID，不會給你遊戲名稱！
            var url = $"https://api.steampowered.com/IPlayerService/GetOwnedGames/v0001/?key={apiKey}&steamid={steamId}&format=json&include_appinfo=true&include_played_free_games=true";

            var response = await _httpClient.GetAsync(url);

            if (response.IsSuccessStatusCode)
            {
                var jsonString = await response.Content.ReadAsStringAsync();

                // 設定 JsonSerializerOptions 來忽略 JSON 屬性的大小寫差異
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var result = JsonSerializer.Deserialize<SteamOwnedGamesResponse>(jsonString, options);

                return result?.Response?.Games ?? new List<SteamGameDetails>();
            }

            return new List<SteamGameDetails>(); // 如果發生錯誤，回傳空清單
        }
    }
}