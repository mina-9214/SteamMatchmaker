using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SteamMatchMaker.Data;
using SteamMatchMaker.Models;
using SteamMatchMaker.Services;
using System.Security.Claims;
using SteamMatchMaker.Models.ViewModels;

namespace SteamMatchMaker.Controllers
{
    public class HomeController : Controller
    {
        private readonly SteamApiService _steamApiService;
        private readonly ApplicationDbContext _context;

        public HomeController(SteamApiService steamApiService, ApplicationDbContext context)
        {
            _steamApiService = steamApiService;
            _context = context;
        }

        public IActionResult Index()
        {
            return View();
        }

        [Authorize]
        public async Task<IActionResult> MyGameWall()
        {
            var claimUrl = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var steamId = claimUrl.Split('/').Last();
            var nickname = User.Identity.Name;

            var dbUser = await _context.Users.FirstOrDefaultAsync(u => u.SteamId == steamId);
            if (dbUser == null)
            {
                dbUser = new User { SteamId = steamId, Nickname = nickname };
                _context.Users.Add(dbUser);
                await _context.SaveChangesAsync();
            }

            var myGames = await _steamApiService.GetOwnedGamesAsync(steamId);

            var top10Games = myGames
                .Where(g => g.Playtime_Forever > 0)
                .OrderByDescending(g => g.Playtime_Forever)
                .Take(10)
                .ToList();

            var oldPrefs = _context.UserGamePreferences
                .Where(p => p.UserId == dbUser.Id && p.PreferenceType == "AutoTop10");
            _context.UserGamePreferences.RemoveRange(oldPrefs);

            foreach (var apiGame in top10Games)
            {
                var dbGame = await _context.Games.FirstOrDefaultAsync(g => g.SteamAppId == apiGame.Appid.ToString());
                if (dbGame == null)
                {
                    dbGame = new Game { SteamAppId = apiGame.Appid.ToString(), Name = apiGame.Name };
                    _context.Games.Add(dbGame);
                }

                _context.UserGamePreferences.Add(new UserGamePreference
                {
                    User = dbUser,
                    Game = dbGame,
                    PreferenceType = "AutoTop10",
                    Playtime = apiGame.Playtime_Forever
                });
            }

            await _context.SaveChangesAsync();

            return View(top10Games);
        }
        public async Task<IActionResult> Main()
        {
            var globalTop10Raw = await _context.UserGamePreferences
                .Where(p => p.PreferenceType == "AutoTop10")
                .GroupBy(p => new { p.Game.SteamAppId, p.Game.Name })
                .Select(group => new
                {
                    SteamAppId = group.Key.SteamAppId,
                    Name = group.Key.Name,
                    TotalPlaytime = group.Sum(p => p.Playtime)
                })
                .OrderByDescending(g => g.TotalPlaytime)
                .Take(10)
                .ToListAsync();

            var globalTop10 = globalTop10Raw
                .Select(g => new SteamGameDetails
                {
                    Appid = int.Parse(g.SteamAppId),
                    Name = g.Name,
                    Playtime_Forever = g.TotalPlaytime
                })
                .ToList();

            ViewBag.IsGlobal = true;

            return View(globalTop10);
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> GameMatch()
        {
            var mySteamId = User.FindFirstValue(ClaimTypes.NameIdentifier).Split('/').Last();
            var myDbUser = await _context.Users.FirstOrDefaultAsync(u => u.SteamId == mySteamId);

            var myOwnedGames = await _steamApiService.GetOwnedGamesAsync(mySteamId);
            var myOwnedGameIds = myOwnedGames.Select(g => g.Appid.ToString()).ToList();

            var myFavoriteGameIds = await _context.UserGamePreferences
                .Where(p => p.UserId == myDbUser.Id && p.PreferenceType == "Favorite")
                .Select(p => p.GameId)
                .ToListAsync();

            if (!myFavoriteGameIds.Any())
            {
                ViewBag.ErrorMessage = "你必須先在「建立夥伴小圖卡」設定你的最愛遊戲，我們才能幫你推薦喔！";
                return View(new List<Game>());
            }

            var soulmateIds = await _context.UserGamePreferences
                .Where(p => p.UserId != myDbUser.Id)
                .Where(p => p.PreferenceType == "Favorite" && myFavoriteGameIds.Contains(p.GameId))
                .Select(p => p.UserId)
                .Distinct()
                .ToListAsync();

            var recommendedGames = await _context.UserGamePreferences
                .Where(p => soulmateIds.Contains(p.UserId))
                .Where(p => !myOwnedGameIds.Contains(p.Game.SteamAppId))
                .GroupBy(p => p.Game)
                .OrderByDescending(g => g.Count())
                .Take(3)
                .Select(g => g.Key)
                .ToListAsync();

            return View(recommendedGames);
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> CreatePartnerCard()
        {
            var steamId = User.FindFirstValue(ClaimTypes.NameIdentifier).Split('/').Last();

            var dbUser = await _context.Users.FirstOrDefaultAsync(u => u.SteamId == steamId);

            var viewModel = new PartnerCardViewModel
            {
                Nickname = dbUser?.Nickname ?? User.Identity.Name,
                Age = dbUser?.Age,
                DiscordId = dbUser?.DiscordId,
                SteamProfileUrl = dbUser?.SteamProfileUrl
            };

            return View(viewModel);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreatePartnerCard(PartnerCardViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (model.FavoriteGameIds.Count > 3 || model.LikedGameIds.Count > 10 || model.WantToPlayGameIds.Count > 5)
            {
                ModelState.AddModelError("", "遊戲數量超過限制！系統已攔截異常請求。");
                return View(model);
            }

            var steamId = User.FindFirstValue(ClaimTypes.NameIdentifier).Split('/').Last();
            var dbUser = await _context.Users.FirstOrDefaultAsync(u => u.SteamId == steamId);

            dbUser.Nickname = model.Nickname;
            dbUser.Age = model.Age;
            dbUser.DiscordId = model.DiscordId;
            dbUser.SteamProfileUrl = model.SteamProfileUrl;

            var oldPrefs = _context.UserGamePreferences.Where(p =>
                p.UserId == dbUser.Id &&
                (p.PreferenceType == "Favorite" || p.PreferenceType == "Liked" || p.PreferenceType == "WantToPlay"));
            _context.UserGamePreferences.RemoveRange(oldPrefs);

            var myGames = await _steamApiService.GetOwnedGamesAsync(steamId);

            async Task AddGamePreference(List<int> ids, string prefType, bool fromSteamApi)
            {
                foreach (var id in ids)
                {
                    string gameName = "";
                    int playtime = 0;

                    if (fromSteamApi)
                    {
                        var apiGame = myGames.FirstOrDefault(g => g.Appid == id);
                        if (apiGame == null) continue;
                        gameName = apiGame.Name;
                        playtime = apiGame.Playtime_Forever;
                    }
                    else
                    {
                        var dbGameExist = await _context.Games.FirstOrDefaultAsync(g => g.SteamAppId == id.ToString());
                        if (dbGameExist == null) continue;
                        gameName = dbGameExist.Name;
                    }

                    var dbGame = await _context.Games.FirstOrDefaultAsync(g => g.SteamAppId == id.ToString());
                    if (dbGame == null)
                    {
                        dbGame = new Game { SteamAppId = id.ToString(), Name = gameName };
                        _context.Games.Add(dbGame);
                    }

                    _context.UserGamePreferences.Add(new UserGamePreference
                    {
                        User = dbUser,
                        Game = dbGame,
                        PreferenceType = prefType,
                        Playtime = playtime
                    });
                }
            }

            await AddGamePreference(model.FavoriteGameIds, "Favorite", fromSteamApi: true);
            await AddGamePreference(model.LikedGameIds, "Liked", fromSteamApi: true);
            await AddGamePreference(model.WantToPlayGameIds, "WantToPlay", fromSteamApi: false);

            await _context.SaveChangesAsync();

            return RedirectToAction("DestinedPartner");
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> DestinedPartner()
        {
            var steamId = User.FindFirstValue(ClaimTypes.NameIdentifier).Split('/').Last();

            var dbUser = await _context.Users
                .Include(u => u.GamePreferences)
                    .ThenInclude(p => p.Game)
                .FirstOrDefaultAsync(u => u.SteamId == steamId);

            if (dbUser == null || !dbUser.GamePreferences.Any())
            {
                return RedirectToAction("CreatePartnerCard");
            }

            return View(dbUser);
        }
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> RunMatchAlgorithm()
        {
            var mySteamId = User.FindFirstValue(ClaimTypes.NameIdentifier).Split('/').Last();
            var myDbUser = await _context.Users.FirstOrDefaultAsync(u => u.SteamId == mySteamId);

            var myGameIds = await _context.UserGamePreferences
                .Where(p => p.UserId == myDbUser.Id && p.PreferenceType != "AutoTop10")
                .Select(p => p.GameId)
                .ToListAsync();

            if (!myGameIds.Any())
            {
                return Json(new { success = false, message = "你還沒有建立小圖卡喔！" });
            }

            var matchedUser = await _context.UserGamePreferences
                .Where(p => p.UserId != myDbUser.Id)
                .Where(p => p.PreferenceType != "AutoTop10")
                .Where(p => myGameIds.Contains(p.GameId))
                .GroupBy(p => p.UserId)
                .Select(group => new
                {
                    UserId = group.Key,
                    TotalScore = group.Sum(p =>
                        p.PreferenceType == "Favorite" ? 10 :
                        p.PreferenceType == "Liked" ? 5 : 3)
                })
                .OrderByDescending(x => x.TotalScore)
                .FirstOrDefaultAsync();

            await Task.Delay(3500);

            if (matchedUser == null)
            {
                return Json(new { success = false, message = "太邊緣了，目前資料庫裡還沒有和你重疊的玩家QQ" });
            }

            return Json(new { success = true, matchedUserId = matchedUser.UserId });
        }
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> MatchResult(int partnerId)
        {
            var partner = await _context.Users
                .Include(u => u.GamePreferences)
                    .ThenInclude(p => p.Game)
                .FirstOrDefaultAsync(u => u.Id == partnerId);

            if (partner == null) return NotFound();

            return View(partner);
        }

        // === 開發者測試專用後門 ===
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> SeedFakePartner()
        {
            var mySteamId = User.FindFirstValue(ClaimTypes.NameIdentifier).Split('/').Last();
            var myDbUser = await _context.Users
                .Include(u => u.GamePreferences)
                .ThenInclude(p => p.Game)
                .FirstOrDefaultAsync(u => u.SteamId == mySteamId);

            var myFavoriteGames = myDbUser.GamePreferences
                .Where(p => p.PreferenceType == "Favorite")
                .Select(p => p.Game)
                .ToList();

            if (!myFavoriteGames.Any())
            {
                return Content("請先去建立你的小圖卡，並挑選最愛遊戲，我才能幫你捏假資料喔！");
            }

            var fakeSteamId = "99999999999999999";
            var fakeUser = await _context.Users.FirstOrDefaultAsync(u => u.SteamId == fakeSteamId);

            if (fakeUser == null)
            {
                fakeUser = new User
                {
                    SteamId = fakeSteamId,
                    Nickname = "👾 來自未來的測試機器人",
                    Age = 99,
                    DiscordId = "TestBot#0000",
                    SteamProfileUrl = "https://steamcommunity.com/"
                };
                _context.Users.Add(fakeUser);
                await _context.SaveChangesAsync();
            }

            var oldPrefs = _context.UserGamePreferences.Where(p => p.UserId == fakeUser.Id);
            _context.UserGamePreferences.RemoveRange(oldPrefs);

            foreach (var game in myFavoriteGames)
            {
                _context.UserGamePreferences.Add(new UserGamePreference
                {
                    User = fakeUser,
                    Game = game,
                    PreferenceType = "Favorite",
                    Playtime = 9999
                });
            }

            await _context.SaveChangesAsync();

            return Content("🎉 假資料(測試機器人) 建立成功！你們擁有完全一樣的最愛遊戲！請回上一頁點擊配對！");
        }
    }
}