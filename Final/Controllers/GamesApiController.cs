using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using SteamMatchMaker.Services;
using SteamMatchMaker.Data;
using Microsoft.EntityFrameworkCore;

namespace SteamMatchMaker.Controllers
{
    // 設定這個 API 的網址會是 /api/GamesApi
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class GamesApiController : ControllerBase
    {
        private readonly SteamApiService _steamApiService;
        private readonly ApplicationDbContext _context;

        public GamesApiController(SteamApiService steamApiService, ApplicationDbContext context)
        {
            _steamApiService = steamApiService;
            _context = context;
        }

        // 1. 搜尋「已擁有」的遊戲 (供最愛、喜歡清單使用)
        // 網址：/api/GamesApi/search-owned?q=關鍵字
        [HttpGet("search-owned")]
        public async Task<IActionResult> SearchOwned(string q)
        {
            var steamId = User.FindFirstValue(ClaimTypes.NameIdentifier).Split('/').Last();
            // 去 Steam 抓取玩家擁有的遊戲清單
            var myGames = await _steamApiService.GetOwnedGamesAsync(steamId);

            // C# LINQ 查詢
            var query = myGames.AsQueryable();
            if (!string.IsNullOrEmpty(q))
            {
                // 如果有輸入關鍵字，就過濾名稱包含關鍵字的遊戲 (忽略大小寫)
                query = query.Where(g => g.Name.Contains(q, StringComparison.OrdinalIgnoreCase));
            }

            // Select2 前端套件規定，回傳的 JSON 必須包含 id 和 text 屬性
            var results = query.Take(20).Select(g => new {
                id = g.Appid,
                text = g.Name
            }).ToList();

            return Ok(new { results = results });
        }

        // 2. 搜尋「所有」遊戲 (供想玩清單使用)
        [HttpGet("search-all")]
        public async Task<IActionResult> SearchAll(string q)
        {
            // 要瞬間搜尋 Steam 15 萬款遊戲，我們需要寫一個背景排程把資料倒進資料庫。
            // 為了先推進進度，我們這裡先搜尋「我們自己資料庫裡已知的遊戲」！
            var query = _context.Games.AsQueryable();

            if (!string.IsNullOrEmpty(q))
            {
                query = query.Where(g => g.Name.Contains(q));
            }

            var results = await query.Take(20).Select(g => new {
                id = int.Parse(g.SteamAppId),
                text = g.Name
            }).ToListAsync();

            return Ok(new { results = results });
        }
    }
}